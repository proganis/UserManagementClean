namespace UserManagement.Application.Common.Models;

public class Result<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string? ErrorMessage { get; }
    public List<string> ValidationErrors { get; } = new();

    protected Result(bool isSuccess, T? value, string? errorMessage = null)
    {
        IsSuccess = isSuccess;
        Value = value;
        ErrorMessage = errorMessage;
    }

    public static Result<T> Success(T value) => new(true, value);
    public static Result<T> Failure(string errorMessage) => new(false, default, errorMessage);
    public static Result<T> ValidationError(List<string> errors) 
    {
        var result = new Result<T>(false, default, "Validation failed");
        result.ValidationErrors.AddRange(errors);
        return result;
    }
}
