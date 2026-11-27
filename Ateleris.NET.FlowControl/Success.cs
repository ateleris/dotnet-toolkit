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

    public static Task<ResultOrError<T, E>> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<Task<ResultOrError<T, E>>> next)
        where E : Error
        => first.Then(_ => next());

    public static Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<Task<ResultOrError<T, E>>> next)
        where E : Error
        => first.Then(_ => next());

    public static ResultOrError<T, E> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<ResultOrError<T, E>> next)
        where E : Error
        => first.Then(_ => next());

    public static Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<ResultOrError<T, E>> next)
        where E : Error
        => first.Then(_ => next());

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<Task<T>> next)
        where E : Error
        => first is E error ? error : await next();

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<Task<T>> next)
        where E : Error
        => await (await first).Then(next);

    public static ResultOrError<T, E> Then<T, E>(
        this ResultOrError<Success, E> first,
        Func<T> next)
        where E : Error
        => first is E error ? error : next();

    public static async Task<ResultOrError<T, E>> Then<T, E>(
        this Task<ResultOrError<Success, E>> first,
        Func<T> next)
        where E : Error
        => (await first).Then(next);

    public static TOut Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
        => result is E error ? onError(error) : onSuccess();

    public static async Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
        => result is E error ? onError(error) : await onSuccess();

    public static async Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
        => result is E error ? await onError(error) : onSuccess();

    public static Task<TOut> Match<E, TOut>(
        this ResultOrError<Success, E> result,
        Func<Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
        => result is E error ? onError(error) : onSuccess();

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<TOut> onSuccess,
        Func<E, TOut> onError)
        where E : Error
        => (await task).Match(onSuccess, onError);

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<Task<TOut>> onSuccess,
        Func<E, TOut> onError)
        where E : Error
        => await (await task).Match(onSuccess, onError);

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<TOut> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
        => await (await task).Match(onSuccess, onError);

    public static async Task<TOut> Match<E, TOut>(
        this Task<ResultOrError<Success, E>> task,
        Func<Task<TOut>> onSuccess,
        Func<E, Task<TOut>> onError)
        where E : Error
        => await (await task).Match(onSuccess, onError);
}
