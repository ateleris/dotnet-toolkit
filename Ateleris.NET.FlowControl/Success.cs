using System;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public readonly record struct Success;

public static class SuccessExtensions
{
    public static async Task<ResultOrError<Success, E>> OnError<E>(
        this Task<ResultOrError<Success, E>> op,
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

    public static async Task<ResultOrError<Success, E>> Then<E>(
        this Task<ResultOrError<Success, E>> first,
        Func<Task<ResultOrError<Success, E>>> next)
        where E : Error
    {
        var result = await first;
        if (result is E)
        {
            return result;
        }

        return await next();
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<Task<ResultOrError<T, E>>> next)
        where E : Error
    {
        if (first is E error)
        {
            return error;
        }

        return await next();
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<Task<ResultOrError<T, E>>> next)
        where E : Error
    {
        var result = await first;
        if (result is E error)
        {
            return error;
        }

        return await next();
    }

    public static ResultOrError<T, E> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<ResultOrError<T, E>> next)
        where E : Error
    {
        if (first is E error)
        {
            return error;
        }

        return next();
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<ResultOrError<T, E>> next)
        where E : Error
    {
        var result = await first;
        if (result is E error)
        {
            return error;
        }

        return next();
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<Task<T>> next)
        where E : Error
    {
        if (first is E error)
        {
            return error;
        }

        var value = await next();
        return value;
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<Task<T>> next)
        where E : Error
    {
        var result = await first;
        if (result is E error)
        {
            return error;
        }

        var value = await next();
        return value;
    }

    public static ResultOrError<T, E> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<T> next)
        where E : Error
    {
        if (first is E error)
        {
            return error;
        }

        return next();
    }

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<T> next)
        where E : Error
    {
        var result = await first;
        if (result is E error)
        {
            return error;
        }

        return next();
    }

    public static TOut Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        return result is E error ? onError(error) : onSuccess();
    }

    public static async Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        return result is E error ? onError(error) : await onSuccess();
    }

    public static async Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        return result is E error ? await onError(error) : onSuccess();
    }

    public static async Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        return result is E error ? await onError(error) : await onSuccess();
    }

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return result.Match(onSuccess, onError);
    }

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        return await result.Match(onSuccess, onError);
    }

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return await result.Match(onSuccess, onError);
    }

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        return await result.Match(onSuccess, onError);
    }
}
