using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Infrastructure;

public class DomainExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // 3 дод. 1. Помилки парсингу JSON  -> 400 
        if (exception is BadHttpRequestException)
        {
            var badRequestProblem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = "Некоректний формат JSON (перевірте типи даних, наприклад, передано рядок замість числа)."
            };
            
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await httpContext.Response.WriteAsJsonAsync(badRequestProblem, cancellationToken);
            return true;
        }

        // 3 дод. Бізнес-помилки  -> 409 Conflict
        if (exception is DomainException || exception is ArgumentException)
        {
            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = exception.Message
            };
            
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
            return true;
        }
        
        return false;
    }
}