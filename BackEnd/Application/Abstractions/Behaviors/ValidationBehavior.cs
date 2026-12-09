using System.Linq;
using System.Reflection;
using Domain.Common;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace Application.Abstractions.Behaviors;

/// <summary>
/// Must implement <see cref="IPipelineBehavior{TRequest,TResponse}"/> with the same
/// generic arity as the request handler MediatR resolves (<c>TResponse</c> is e.g.
/// <see cref="Result{TValue}"/>, not the unwrapped value), or DI cannot close
/// <c>ValidationBehavior&lt;,&gt;</c> and validators are never invoked.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private static readonly MethodInfo GenericResultFailureMethod =
        typeof(Result).GetMethods(BindingFlags.Public | BindingFlags.Static)
            .Single(m => m.Name == nameof(Result.Failure) && m.IsGenericMethodDefinition
                && m.GetParameters() is [{ ParameterType: var p }] && p == typeof(Error));

    private readonly IEnumerable<IValidator<TRequest>> _validators;

    public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
    {
        _validators = validators;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!_validators.Any())
        {
            return await next();
        }

        var validationFailures = new List<ValidationFailure>();
        foreach (var validator in _validators)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var result = await validator.ValidateAsync(new ValidationContext<TRequest>(request), cancellationToken);
            validationFailures.AddRange(result.Errors);
        }

        if (validationFailures.Count == 0)
        {
            return await next();
        }

        var validationError = CreateValidationError(validationFailures.ToArray());
        return AsResultFailure(validationError);
    }

    private static TResponse AsResultFailure(Error error)
    {
        if (typeof(TResponse) == typeof(Result))
        {
            return (TResponse)(object)Result.Failure(error);
        }

        Type responseType = typeof(TResponse);
        if (responseType.IsGenericType && responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            Type valueType = responseType.GetGenericArguments()[0];
            object failure = GenericResultFailureMethod.MakeGenericMethod(valueType)
                .Invoke(null, new object[] { error })!;
            return (TResponse)failure;
        }

        throw new InvalidOperationException(
            $"Validation failed but response type {typeof(TResponse).FullName} is not a Result type.");
    }

    private static ValidationError CreateValidationError(ValidationFailure[] validationFailures) =>
        new(validationFailures.Select(ToValidationError).ToArray());

    private static Error ToValidationError(ValidationFailure failure)
    {
        var code = string.IsNullOrWhiteSpace(failure.ErrorCode)
            ? "Validation.Unknown"
            : failure.ErrorCode;

        return new Error(code, failure.ErrorMessage, ErrorType.Validation, failure.PropertyName);
    }
}
