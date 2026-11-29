using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Shared.Core.Domain.Exceptions;
using ValidationException = Shared.Core.Domain.Exceptions.ValidationException;

namespace Shared.Mvc.Handlers
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception,
            CancellationToken cancellationToken)
        {
            logger.LogDebug(exception, "An error happened: {Message}", exception.Message);

            var problemDetails = new ProblemDetails
            {
                Instance = httpContext.Request.Path
            };

            switch (exception)
            {
                case BadHttpRequestException badHttp:
                    problemDetails.Title = "Invalid request payload.";
                    problemDetails.Status = badHttp.StatusCode;
                    problemDetails.Detail = badHttp.Message;
                    problemDetails.Extensions["code"] = "INVALID_REQUEST_PAYLOAD";
                    break;
                case JsonException jsonEx:
                    problemDetails.Title = "One or more validation errors occurred.";
                    problemDetails.Status = (int)HttpStatusCode.BadRequest;
                    problemDetails.Detail = jsonEx.Message;
                    problemDetails.Extensions["code"] = "INVALID_JSON";
                    if (!string.IsNullOrWhiteSpace(jsonEx.Path))
                    {
                        var propName = jsonEx.Path.TrimStart('$', '.').ToLowerInvariant();
                        if (string.IsNullOrWhiteSpace(propName)) propName = "body";
                        problemDetails.Extensions["errors"] = new Dictionary<string, string[]>
                        {
                            [propName] = ["INVALID_FORMAT"]
                        };
                    }
                    break;
                case FormatException formatEx:
                    problemDetails.Title = "One or more validation errors occurred.";
                    problemDetails.Status = (int)HttpStatusCode.BadRequest;
                    problemDetails.Detail = formatEx.Message;
                    problemDetails.Extensions["code"] = "INVALID_FORMAT";
                    break;
                case EntityNotFoundException enf:
                    problemDetails.Title = "Entity not found.";
                    problemDetails.Status = (int)HttpStatusCode.NotFound;
                    problemDetails.Detail = enf.Message;
                    break;
                case IllegalDomainException illegal:
                    problemDetails.Title = "One or more validation errors occurred.";
                    problemDetails.Status = (int)HttpStatusCode.BadRequest;
                    problemDetails.Detail = illegal.Message;
                    break;
                case InvalidRequestException invalid:
                    problemDetails.Title = "One or more validation errors occurred.";
                    problemDetails.Status = (int)HttpStatusCode.BadRequest;
                    problemDetails.Detail = invalid.Message;
                    break;
                case DuplicateEntityException duplicate:
                    problemDetails.Title = "Duplicate resource";
                    problemDetails.Status = (int)HttpStatusCode.Conflict;
                    problemDetails.Detail = duplicate.Message;
                    break;
                case AuthenticationRequiredException auth:
                    problemDetails.Title = "Authenticateion Required";
                    problemDetails.Status = (int)HttpStatusCode.Unauthorized;
                    problemDetails.Detail = auth.Message;
                    break;
                case Shared.Core.Domain.Exceptions.UnauthorizedAccessException unauthorized:
                    problemDetails.Title = "Forbidden";
                    problemDetails.Status = (int)HttpStatusCode.Forbidden;
                    problemDetails.Detail = unauthorized.Message;
                    break;
                case FluentValidation.ValidationException validation:

                    // TODO: Refactor this code later. 
                    // We must convert UsernameReserved error to http 409 conflict error.
                    // ==============================
                    if (validation.Errors.Any(x => x.ErrorCode == "USERNAME_RESERVED"))
                    {
                        problemDetails.Title = "Conflict";
                        problemDetails.Status = (int)HttpStatusCode.Conflict;
                        problemDetails.Detail = "This username is reserved.";
                        problemDetails.Extensions["code"] = "USERNAME_RESERVED";
                        break;
                    }

                    // ==============================

                    problemDetails.Extensions.Add(
                        "errors",
                        validation.Errors.GroupBy(x => x.PropertyName.Trim())
                            .ToDictionary(
                                keySelector: g => g.Key.Trim().ToLowerInvariant(),
                                elementSelector: g => g.Select(e => e.ErrorCode).ToList()
                            )
                    );

                    problemDetails.Title = "One or more validation errors occurred.";
                    problemDetails.Status = (int)HttpStatusCode.BadRequest;
                    problemDetails.Extensions["code"] = "VALIDATION_ERROR";
                    break;
                case AppException appEx:
                    problemDetails.Title = appEx.Title;
                    problemDetails.Status = appEx.Status;
                    problemDetails.Detail = appEx.Message;
                    problemDetails.Extensions["code"] = appEx.Code;
                    if (appEx is TooManyRequestsException { RetryAfterSeconds: not null } tmrEx)
                    {
                        httpContext.Response.Headers.RetryAfter = tmrEx.RetryAfterSeconds.Value.ToString();
                    }


                    if (appEx is ValidationException validationEx)
                    {
                        if (validationEx.Errors.Values.Any(codes => codes.Contains("USERNAME_RESERVED")))
                        {
                            problemDetails.Title = "Conflict";
                            problemDetails.Status = (int)HttpStatusCode.Conflict;
                            problemDetails.Detail = "This username is reserved.";
                            problemDetails.Extensions["code"] = "USERNAME_RESERVED";
                            break;
                        }

                        problemDetails.Extensions["errors"] = validationEx.Errors;
                    }

                    foreach (var ext in appEx.Extensions)
                    {
                        problemDetails.Extensions[ext.Key] = ext.Value;
                    }

                    break;
                default:
                    logger.LogError(exception, "An error happened: {Message}", exception.Message);
                    problemDetails.Title = "Server error.";
                    problemDetails.Status = (int)HttpStatusCode.InternalServerError;
                    problemDetails.Detail = "An unexpected server error happened.";
                    break;
            }


            httpContext.Response.StatusCode = problemDetails.Status.Value;
            httpContext.Response.ContentType = "application/problem+json";


            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            return true;
        }
    }
}