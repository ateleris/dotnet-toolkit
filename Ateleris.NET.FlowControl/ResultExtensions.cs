using System;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public static class ResultExtensions
{
    public static async Task<Result<TOut, E>> Then<TIn, TOut, E>(
        this Task<Result<TIn, E>> first,
        Func<TIn, Task<Result<TOut, E>>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<Result<TOut, E>> Then<TIn, TOut, E>(
        this Task<Result<TIn, E>> first,
        Func<TIn, Result<TOut, E>> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<Result<E>> Then<TIn, E>(
        this Task<Result<TIn, E>> first,
        Func<TIn, Task<Result<E>>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<Result<E>> Then<TIn, E>(
        this Task<Result<TIn, E>> first,
        Func<TIn, Result<E>> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<Result<E>> Then<E>(
        this Task<Result<E>> first,
        Func<Task<Result<E>>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<Result<E>> Then<E>(
        this Task<Result<E>> first,
        Func<Result<E>> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<Result<TOut, E>> Then<TOut, E>(
        this Task<Result<E>> first,
        Func<Task<Result<TOut, E>>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<Result<TOut, E>> Then<TOut, E>(
        this Task<Result<E>> first,
        Func<Result<TOut, E>> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<Result<TOut, E>> Then<TOut, E>(
        this Task<Result<E>> first,
        Func<Task<TOut>> next)
        where E : Error
        => await (await first).Then(next);

    public static async Task<Result<TOut, E>> Then<TOut, E>(
        this Task<Result<E>> first,
        Func<TOut> next)
        where E : Error
        => (await first).Then(next);

    public static async Task<Result<E>> OnError<E>(
        this Task<Result<E>> op,
        Func<E, Task> onError)
        where E : Error
    {
        var result = await op;
        if (result is E error)
        {
            await onError(error);
        }

        return result;
    }

    public static async Task<Result<Success, E>> ToSuccess<T, E>(
        this Task<Result<T, E>> resultTask)
        where E : Error
        => (await resultTask).ToSuccess();

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<Result<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? onError(error) : onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<Result<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? onError(error) : await onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<Result<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? await onError(error) : onSuccess((T)result.Value!);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<Result<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return result is E error ? await onError(error) : await onSuccess((T)result.Value!);
    }
}
