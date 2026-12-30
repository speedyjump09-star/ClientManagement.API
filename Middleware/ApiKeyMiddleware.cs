namespace ClientManagement.API.Middleware;

public class ApiKeyMiddleware : IMiddleware
{
    public const string HeaderName = "X-Api-Key";

    private static readonly string[] ProtectedMethods = ["POST", "PUT", "DELETE"];

    private readonly IConfiguration _config;
    private readonly IProblemDetailsService _problems;

    public ApiKeyMiddleware(IConfiguration config, IProblemDetailsService problems)
    {
        _config = config;
        _problems = problems;
    }

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        if (ProtectedMethods.Contains(context.Request.Method, StringComparer.OrdinalIgnoreCase))
        {
            var expectedKey = _config["ApiKey"];
            var hasKey = context.Request.Headers.TryGetValue(HeaderName, out var actualKey);

            if (string.IsNullOrEmpty(expectedKey) || !hasKey || actualKey != expectedKey)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await _problems.TryWriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context,
                    ProblemDetails =
                    {
                        Title = "Unauthorized",
                        Detail = "Invalid or missing API key"
                    }
                });
                return;
            }
        }

        await next(context);
    }
}
