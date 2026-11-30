using System;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public readonly union Result<T, E>(T, E) where E : Error
{
    [Obsolete("Return a result or an Error", error: true)]
    public Result() : this(default(T)!) { }

    [Obsolete("Use exhaustive pattern matching", error: true)]
    public void Deconstruct(out T? value, out E? error)
    {
        error = Value as E;
        value = Value is T t && error is null ? t : default;
    }

    public E Err => (E)Value!;
    public T Val => (T)Value!;
    public static implicit operator T(Result<T, E> r) => r.Val;

    public Result<Success, E> ToSuccess()
        => Value is E error ? error : new Success();

    public Task Match(Func<T, Task> onSuccess, Func<E, Task> onError)
        => Value is E error ? onError(error) : onSuccess((T)Value!);

    public Result<TOut, E> Then<TOut>(Func<T, Result<TOut, E>> next)
        => Value is E error ? error : next((T)Value!);

    public async Task<Result<TOut, E>> Then<TOut>(Func<T, Task<Result<TOut, E>>> next)
        => Value is E error ? error : await next((T)Value!);

    public Result<E> Then(Func<T, Result<E>> next)
        => Value is E error ? error : next((T)Value!);

    public async Task<Result<E>> Then(Func<T, Task<Result<E>>> next)
        => Value is E error ? error : await next((T)Value!);
}

public readonly union Result<E>(Success, E) where E : Error
{
    public E Err => (E)Value!;

    public static implicit operator Result<E>(Result<Success, E> result)
        => result.Value is E error ? error : new Success();

    public static implicit operator Result<Success, E>(Result<E> result)
        => result.Value is E error ? error : new Success();

    public Result<Success, E> ToSuccess()
        => Value is E error ? error : new Success();

    public Task Match(Func<Task> onSuccess, Func<E, Task> onError)
        => Value is E error ? onError(error) : onSuccess();

    public Result<E> Then(Func<Result<E>> next)
        => Value is E ? this : next();

    public async Task<Result<E>> Then(Func<Task<Result<E>>> next)
        => Value is E ? this : await next();

    public Result<TOut, E> Then<TOut>(Func<Result<TOut, E>> next)
        => Value is E error ? error : next();

    public async Task<Result<TOut, E>> Then<TOut>(Func<Task<Result<TOut, E>>> next)
        => Value is E error ? error : await next();

    public Result<TOut, E> Then<TOut>(Func<TOut> next)
        => Value is E error ? error : next();

    public async Task<Result<TOut, E>> Then<TOut>(Func<Task<TOut>> next)
        => Value is E error ? error : await next();
}
