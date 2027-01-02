using ClientManagement.API.Data;
using ClientManagement.API.ErrorHandling;
using ClientManagement.API.Middleware;
using ClientManagement.API.Repositories;
using ClientManagement.API.Services;
using FluentValidation;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddSimpleConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddControllers();
builder.Services.AddAutoMapper(cfg => { }, typeof(Program));
builder.Services.AddValidatorsFromAssemblyContaining<Program>();
// Scoped, бо всередині використовується AppDbContext, який живе один HTTP-запит.
builder.Services.AddScoped<IClientRepository, ClientRepository>();
// Scoped, бо залежить від Scoped IClientRepository; із Singleton при старті падає InvalidOperationException (cannot consume scoped service from singleton).
builder.Services.AddScoped<IClientService, ClientService>();
// Scoped, бо працює разом із ClientService у межах запиту і не тримає спільного змінного стану.
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
// Singleton, бо це системний годинник без стану, його безпечно ділити між усіма запитами.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddOpenApi();
builder.Services.AddHttpLogging(options =>
{
    options.LoggingFields = HttpLoggingFields.RequestMethod
        | HttpLoggingFields.RequestPath
        | HttpLoggingFields.ResponseStatusCode
        | HttpLoggingFields.Duration;
});
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});
builder.Services.AddRequestTimeouts();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = ctx =>
    {
        if (ctx.HttpContext.Items.TryGetValue(CorrelationIdMiddleware.ItemKey, out var id))
            ctx.ProblemDetails.Extensions["correlationId"] = id;
    };
});
builder.Services.AddTransient<ApiKeyMiddleware>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<NotFoundExceptionHandler>();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

var app = builder.Build();

// Стоїть першим, щоб кожен запит, відповідь і рядок логу мали спільний X-Correlation-Id.
app.UseCorrelationId();

app.Map("/health", branch =>
    branch.Run(async context =>
        await context.Response.WriteAsJsonAsync(new { status = "ok" })));

app.UseHttpLogging();
// Стоїть вище UseExceptionHandler, щоб міряти час і писати реальний статус навіть для 404 і 500.
app.UseRequestTiming();
app.UseExceptionHandler();

app.Use(async (context, next) =>
{
    var config = context.RequestServices.GetRequiredService<IConfiguration>();
    if (config.GetValue<bool>("Maintenance:Enabled"))
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        context.Response.Headers.RetryAfter = "60";

        var problems = context.RequestServices.GetRequiredService<IProblemDetailsService>();
        await problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails =
            {
                Title = "Service Unavailable",
                Detail = "Maintenance mode is enabled"
            }
        });
        return;
    }

    await next();
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "ClientManagement API v1");
    });
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();

app.UseRequestTimeouts();

app.UseResponseCompression();

app.UseAuthorization();

// Стоїть вище MapControllers, щоб відсікати POST, PUT і DELETE без валідного ключа до виклику контролера.
app.UseMiddleware<ApiKeyMiddleware>();

app.MapControllers();

app.Run();
