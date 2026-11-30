namespace MyFirstApi.Exceptions;

public static class ErrorCodes
{
    public const string ValidationFailed = "VALIDATION_FAILED"; // 新增
    public const string ProductNameExists = "PRODUCT_NAME_EXISTS";
    public const string ProductNotFound = "PRODUCT_NOT_FOUND";
    public const string InvalidParameter = "INVALID_PARAMETER";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string InternalServerError = "INTERNAL_SERVER_ERROR";
}