using Domain.Common;
using MediatR;
using Application.Abstractions.Persistence;

namespace Application.Abstractions.Behaviors;

public sealed class TransactionBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ITransactionManager _transactionManager;

    public TransactionBehavior(ITransactionManager transactionManager)
    {
        _transactionManager = transactionManager;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (!typeof(TRequest).Name.EndsWith("Command", StringComparison.OrdinalIgnoreCase))
        {
            return await next();
        }

        if (_transactionManager.HasActiveTransaction)
        {
            try
            {
                var response = await next();
                if (IsFailureResult(response)) _transactionManager.DiscardChanges();
                return response;
            }
            catch
            {
                _transactionManager.DiscardChanges();
                throw;
            }
        }

        var committed = false;
        try
        {
            await using var transaction = await _transactionManager.BeginTransactionAsync(cancellationToken);
            try
            {
                var response = await next();

                if (IsFailureResult(response))
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                    return response;
                }

                await _transactionManager.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                committed = true;

                return response;
            }
            catch
            {
                // Cleanup must still run when the request was cancelled. Preserve
                // the original exception if rollback itself fails.
                try
                {
                    await transaction.RollbackAsync(CancellationToken.None);
                }
                catch
                {
                    // The original exception is propagated below.
                }
                throw;
            }
        }
        finally
        {
            if (!committed) _transactionManager.DiscardChanges();
        }
    }

    private static bool IsFailureResult(TResponse response)
    {
        return response switch
        {
            Result result => result.IsFailure,
            _ => false
        };
    }
}
