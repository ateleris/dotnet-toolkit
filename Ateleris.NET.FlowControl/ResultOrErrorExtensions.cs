using System;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public static class ResultOrErrorExtensions
{
    public static async Task<ResultOrError<TOut, E>> Then<TIn, TOut, E>(
        this Task<ResultOrError<TIn, E>> first,
        Func<TIn, Task<ResultOrError<TOut, E>>> next)
        where E : Error
    {
        var result = await first;
        var (value, error) = result;
        if (error is not null)
        {
            return error;
        }

        return await next(value!);
    }

    public static async Task<ResultOrError<TOut, E>> Then<TIn, TOut, E>(
        this ResultOrError<TIn, E> first,
        Func<TIn, Task<ResultOrError<TOut, E>>> next)
        where E : Error
    {
        var (value, error) = first;
        if (error is not null)
        {
            return error;
        }

        return await next(value!);
    }

    public static async Task<ResultOrError<TOut, E>> Then<TIn, TOut, E>(
        this Task<ResultOrError<TIn, E>> first,
        Func<TIn, ResultOrError<TOut, E>> next)
        where E : Error
    {
        var result = await first;
        var (value, error) = result;
        if (error is not null)
        {
            return error;
        }

        return next(value!);
    }

    public static ResultOrError<TOut, E> Then<TIn, TOut, E>(
        this ResultOrError<TIn, E> first,
        Func<TIn, ResultOrError<TOut, E>> next)
        where E : Error
    {
        var (value, error) = first;
        if (error is not null)
        {
            return error;
        }

        return next(value!);
    }

    public static async Task<ResultOrError<Success, E>> ToSuccess<T, E>(
        this Task<ResultOrError<T, E>> resultTask)
        where E : Error
    {
        var result = await resultTask;
        var (_, error) = result;
        if (error is not null)
        {
            return error;
        }

        return new Success();
    }

    public static ResultOrError<Success, E> ToSuccess<T, E>(
        this ResultOrError<T, E> result)
        where E : Error
    {
        var (_, error) = result;
        if (error is not null)
        {
            return error;
        }

        return new Success();
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        var (value, error) = result;
        return error is null ? onSuccess(value!) : onError(error);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
    {
        var result = await task;
        var (value, error) = result;
        return error is null ? await onSuccess(value!) : onError(error);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        var (value, error) = result;
        return error is null ? onSuccess(value!) : await onError(error);
    }

    public static async Task<TOut> Match<T, E, TOut>(
        this Task<ResultOrError<T, E>> task,
        Func<T, Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
    {
        var result = await task;
        var (value, error) = result;
        return error is null ? await onSuccess(value!) : await onError(error);
    }

    public static Task Match<T, E>(
        this ResultOrError<T, E> result,
        Func<T, Task> onSuccess,
        Func<E, Task> onError)
        where E : Error
    {
        var (value, error) = result;
        return error is null ? onSuccess(value!) : onError(error);
    }
}
