using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Domain.Common;

namespace Web.Api.Extensions
{
    public static class ResultExtensions
    {
        public static TOut Match<TOut>(
               this Result result, 
               Func<TOut> onSuccess,
               Func<Result, TOut> onFailure)
        {
            return result.IsSuccess ? onSuccess() : onFailure(result);
        }

        public static TOut Match<TIn,TOut>(
               this Result<TIn> result, 
               Func<TIn,TOut> onSuccess,
               Func<Result<TIn>, TOut> onFailure)
        {
            return result.IsSuccess ? onSuccess(result.Value) : onFailure(result);
        }

        public static IActionResult ToProblemDetails(this Result result)
        {
            if (result.IsSuccess)
                throw new InvalidOperationException("Cannot convert a successful result to problem details.");
            return Web.Api.Infrastructure.ProblemDetailsMapper.ToResult(result.Error);
        }
    }
}
