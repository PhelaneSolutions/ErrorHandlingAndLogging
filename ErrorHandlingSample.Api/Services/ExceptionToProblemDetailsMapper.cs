using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ErrorHandlingSample.Api.Exceptions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace ErrorHandlingSample.Api.Services;

public interface IExceptionToProblemDetailsMapper
{
    ProblemDetails Map(Exception ex, HttpContext? context = null);
}

public class ExceptionToProblemDetailsMapper : IExceptionToProblemDetailsMapper
{
    public ProblemDetails Map(Exception ex, HttpContext? context = null)
    {
        //this is to check env if prod then hide details, if dev then show details, you can also use config or other ways to determine this
        var includeDetails = context?.RequestServices?.GetService<IWebHostEnvironment>()?.IsDevelopment() == true;

        if (ex is ValidationException vex)
        {
            var p = new ValidationProblemDetails();
            foreach (var kv in vex.Errors)
                p.Errors.Add(kv.Key, kv.Value);
            p.Title = "Validation failed";
            p.Status = StatusCodes.Status400BadRequest;
            p.Detail = includeDetails ? vex.Message : null;
            return p;
        }

        if (ex is NotFoundException nfe)
        {
            return new ProblemDetails
            {
                Title = "Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = includeDetails ? nfe.Message : null
            };
        }

        if (ex is UnauthorizedException)
        {
            return new ProblemDetails
            {
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized
            };
        }

        if (ex is BadRequestException bre)
        {
            return new ProblemDetails
            {
                Title = "Bad Request",
                Status = StatusCodes.Status400BadRequest,
                Detail = includeDetails ? bre.Message : null
            };
        }

        if (ex is ConflictException ce)
        {
            return new ProblemDetails
            {
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = includeDetails ? ce.Message : null
            };
        }

        if (ex is ForbiddenException)
        {
            return new ProblemDetails
            {
                Title = "Forbidden",
                Status = StatusCodes.Status403Forbidden
            };
        }

        if (ex is TooManyRequestsException tre)
        {
            return new ProblemDetails
            {
                Title = "Too Many Requests",
                Status = StatusCodes.Status429TooManyRequests,
                Detail = includeDetails ? tre.Message : null
            };
        }

        return new ProblemDetails
        {
            Title = "An unexpected error occurred",
            Status = StatusCodes.Status500InternalServerError,
            Detail = includeDetails ? ex.Message : "An internal server error occurred."
        };
    }
}
