using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StockTransfer.Application.Exceptions;
using StockTransfer.Domain.Exceptions;

namespace StockTransfer.Api.Errors
{
    /// <summary>Turns known exceptions into Problem Details responses.</summary>
    public class ApiExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService _problemDetails;

        public ApiExceptionHandler(IProblemDetailsService problemDetails)
        {
            _problemDetails = problemDetails;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken cancellationToken)
        {
            (int status, string title, string detail)? problem = Map(exception);

            if (problem is null)
                return false;

            context.Response.StatusCode = problem.Value.status;

            return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = exception,
                ProblemDetails = new ProblemDetails
                {
                    Status = problem.Value.status,
                    Title = problem.Value.title,
                    Detail = problem.Value.detail
                }
            });
        }

        private static (int status, string title, string detail)? Map(Exception exception)
        {
            return exception switch
            {
                NotFoundException => (StatusCodes.Status404NotFound, "Not found", exception.Message),
                ConflictException => (StatusCodes.Status409Conflict, "Conflict", exception.Message),
                InsufficientStockException => (StatusCodes.Status409Conflict, "Insufficient stock", exception.Message),
                InvalidTransferStateException => (StatusCodes.Status409Conflict, "Invalid transfer state", exception.Message),
                DbUpdateConcurrencyException => (StatusCodes.Status409Conflict, "Concurrent update",
                    "The stock changed while your request was processed. Load it again and retry."),
                DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule", exception.Message),
                _ => null
            };
        }
    }
}
