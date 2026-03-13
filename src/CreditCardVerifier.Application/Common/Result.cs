namespace CreditCardVerifier.Application.Common;

public sealed class Result<TValue>
{
    public Result(bool isSuccess, TValue? value, OperationError? error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    public bool IsSuccess { get; }

    public TValue? Value { get; }

    public OperationError? Error { get; }
}
