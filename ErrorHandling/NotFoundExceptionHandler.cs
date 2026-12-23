using Microsoft.AspNetCore.Diagnostics;

namespace ClientManagement.API.ErrorHandling;

public class NotFoundExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problems;

    public NotFoundExceptionHandler(IProblemDetailsService problems)
        => _problems = problems;

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is not NotFoundException) return false;

        context.Response.StatusCode = StatusCodes.Status404NotFound;

        return await _problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = { Title = "Not found", Detail = exception.Message }
        });
    }
}
