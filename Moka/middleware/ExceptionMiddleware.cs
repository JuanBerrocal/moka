using Microsoft.AspNetCore.Mvc;
using Moka.Exceptions;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Moka.middleware
{
    public class ExceptionMiddleware
    {
        private RequestDelegate _next;
        private ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }
        private Task HandleValidationExceptionAsync(HttpContext context, ValidationException ex)
        {
            _logger.LogWarning("A data validation exception ocurred: {Message}", ex.Message);

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";

            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Data validation error.",
                Detail = ex.Message
            };

            return context.Response.WriteAsJsonAsync(problemDetails);
        }

        private Task HandleNotFoundExceptionAsync(HttpContext context, NotFoundException ex)
        {
            _logger.LogError(ex, "The searched item doesnt exists in the database.");

            context.Response.StatusCode = StatusCodes.Status404NotFound;
            context.Response.ContentType = "application/json";

            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Item not found",
                Detail = ex.Message
            };

            return context.Response.WriteAsJsonAsync(problemDetails);
        }
        private Task HandleConflictExceptionAsync(HttpContext context, ConflictException ex)
        {
            _logger.LogError(ex, "Item cant be deleted. It is being used by another entity.");

            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/json";

            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Item cant be deleted",
                Detail = ex.Message
            };

            return context.Response.WriteAsJsonAsync(problemDetails);
        }
        private Task HandleExceptionAsync(HttpContext context, Exception ex)
        {
            _logger.LogError(ex, "An unexpected exception ocurred.");

            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/json";

            var problemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected exception ocurred.",
                Detail = "Please contact the administrator."
            };

            return context.Response.WriteAsJsonAsync(problemDetails);
        }


        public async Task InvokeAsync(HttpContext context) 
        {
            try
            {
                await _next(context);
            }
            catch (ValidationException ex)
            {
                
                await HandleValidationExceptionAsync(context, ex);
            }
            catch (NotFoundException ex)
            {

                await HandleNotFoundExceptionAsync(context, ex);
            }
            catch (ConflictException ex)
            {

                await HandleConflictExceptionAsync(context, ex);
            }
            catch (Exception ex)
            {

                await HandleExceptionAsync(context, ex);
            }
        }

    }
}
