using System.Diagnostics.CodeAnalysis;

namespace Domain.Common
{
    public class Result
    {
       public Result(bool isSuccess,Error error)
        {
            ArgumentNullException.ThrowIfNull(error);
            if (isSuccess && error != Error.None ||
                !isSuccess && error == Error.None
                ) 
            {
                throw new ArgumentException("Invalid error",nameof(error));
            }

            IsSuccess = isSuccess;
            Error = error;
        } 

        public bool IsSuccess { get; }

        public bool IsFailure => !IsSuccess;

        public Error Error { get; }
         
        public static Result Success() => new (true, Error.None);

        public static Result<TValue> Success<TValue>(TValue value) =>
            value is not null ? new(value, true, Error.None) : Failure<TValue>(Error.NullValue);
        public static Result Failure(Error error) => new (false, error);

        public static Result<TValue> Failure<TValue> (Error error) =>
            new (default!,false, error);

     
    }
    public class Result<TValue> : Result
    {
        private readonly TValue _value;
        public Result(TValue value , bool IsSuccess,Error error) :
            base(IsSuccess, error)
        {
            if (IsSuccess && value is null) throw new ArgumentNullException(nameof(value));
            _value = value;
        }


        [NotNull]
        public TValue Value => IsSuccess
            ? _value!
            : throw new InvalidOperationException("The value of a failure result can't be accessed.");

        public static implicit operator Result<TValue>(TValue Value) =>
            Value is not null ? Success(Value) : Failure<TValue>(Error.NullValue);

        public static Result<TValue> ValidationFailuer(Error error) =>
            new(default!, false, error);
    }
}
