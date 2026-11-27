using System;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public static class ResultOrErrorExtensions
{
    public static async Task<ResultOrError<TOut, E>> Then<TIn, TOut, E>(
        this Task<ResultOrError<TIn, E>> first,
        Func<TIn, Task<ResultOrError<TOut, E>>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<ResultOrError<TOut, E>> Then<TIn, TOut, E>(
        this Task<ResultOrError<TIn, E>> first,
        Func<TIn, ResultOrError<TOut, E>> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<ResultOrError<Success, E>> ToSuccess<T, E>(
        this Task<ResultOrError<T, E>> resultTask)
        where E : Error
        => (await resultTask).ToSuccess();

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? onError(error) : onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? onError(error) : await onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? await onError(error) : onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? await onError(error) : await onSuccess((T)result.Value!);
    }
}
