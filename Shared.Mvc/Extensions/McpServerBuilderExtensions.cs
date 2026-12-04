using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Protocol;
using Shared.Core.Domain.Exceptions;

namespace Shared.Mvc.Extensions;

public static class McpServerBuilderExtensions
{
    public static IMcpServerBuilder AddSharedMcpExceptionFilter(this IMcpServerBuilder builder)
    {
        return builder.WithRequestFilters(filters =>
            filters.AddCallToolFilter(next => async (context, cancellationToken) =>
            {
                try
                {
                    return await next(context, cancellationToken);
                }
                catch (ValidationException ex)
                {
                    var details = ex.DomainErrors.Count > 0
                        ? string.Join("; ", ex.DomainErrors.Select(e => $"[{e.Code}] {e.Property}: {e.Message}"))
                        : string.Join("; ", ex.Errors.SelectMany(kv => kv.Value.Select(code => $"[{code}] {kv.Key}")));

                    return CreateErrorResult($"[{ex.Code}] {details}");
                }
                catch (FluentValidation.ValidationException ex)
                {
                    var details = string.Join("; ", ex.Errors.Select(e =>
                        $"[{e.ErrorCode}] {e.PropertyName}: {e.ErrorMessage}"));

                    return CreateErrorResult($"[VALIDATION_ERROR] {details}");
                }
                catch (AppException ex)
                {
                    return CreateErrorResult($"[{ex.Code}] {ex.Message}");
                }
            }));
    }

    private static CallToolResult CreateErrorResult(string text) => new()
    {
        IsError = true,
        Content = [new TextContentBlock { Text = text }]
    };
}
