namespace Shared.Core.Domain.Exceptions;

public class BadRequestException : AppException


{
    public BadRequestException(
        string message,
        string code) : base(
        message,
        code: code,
        status: 400,
        title: "Bad Request",
        extensions: new Dictionary<string, object?>()
    )
    {
    }

    public BadRequestException(
        string message,
        string code,
        Dictionary<string, object?>? extensions = null) : base(
        message,
        code: code,
        status: 400,
        title: "Bad Request",
        extensions: extensions ?? new Dictionary<string, object?>()
    )
    {
    }
}