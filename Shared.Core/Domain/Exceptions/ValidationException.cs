namespace Shared.Core.Domain.Exceptions;

public class ValidationException : AppException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }
    public IReadOnlyList<DomainValidationError> DomainErrors { get; }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base(
            message: "One or more validation errors occurred.",
            code: "VALIDATION_ERROR",
            status: 400,
            title: "Validation Error"
        )
    {
        Errors = errors;
        DomainErrors = errors
            .SelectMany(kv => kv.Value.Select(code => new DomainValidationError(code, code, kv.Key)))
            .ToArray();
    }

    public ValidationException(IEnumerable<DomainValidationError> domainErrors)
        : base(
            message: "Validation of domain rules failed.",
            code: "VALIDATION_ERROR",
            status: 400,
            title: "Validation Error"
        )
    {
        var errorList = domainErrors.ToArray();
        DomainErrors = errorList;
        Errors = errorList
            .GroupBy(
                e => string.IsNullOrWhiteSpace(e.Property) ? "general" : e.Property,
                e => e.Code
            )
            .ToDictionary(
                g => g.Key,
                g => g.ToArray()
            );
    }

    public ValidationException(string property, string errorCode)
        : this(new Dictionary<string, string[]>
        {
            [property] = [errorCode]
        })
    {
    }
}
