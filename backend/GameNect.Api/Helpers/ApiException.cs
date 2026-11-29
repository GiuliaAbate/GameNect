using GameNect.Api.Models.Enums;

namespace GameNect.Api.Helpers;

public class ApiException : Exception
{
    public ExceptionError ErrorType { get; }

    public ApiException(ExceptionError errorType, string message) : base(message)
    {
        ErrorType = errorType;
    }
}