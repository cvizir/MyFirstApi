namespace MyFirstApi.Exceptions;

public class BusinessException : Exception
{
    public string ErrorCode { get; }
    public int StatusCode { get; }

    public BusinessException(
        string errorCode,
        string message,
        int statusCode = StatusCodes.Status400BadRequest) : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}