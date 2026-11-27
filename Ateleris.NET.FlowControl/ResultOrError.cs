using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public readonly union ResultOrError<T, E>(T, E) where E : Error
{
    [Obsolete("Return a result or an Error", error: true)]
    public ResultOrError() : this(default(T)!) { }

    [Obsolete("Use exhaustive pattern matching", error: true)]
    public void Deconstruct(out T? value, out E? error)
    {
        error = Value as E;
        value = Value is T t && error is null ? t : default;
    }

    public ResultOrError<Success, E> ToSuccess()
        => Value is E error ? error : new Success();

    public Task Match(Func<T, Task> onSuccess, Func<E, Task> onError)
        => Value is E error ? onError(error) : onSuccess((T)Value!);

    public ResultOrError<TOut, E> Then<TOut>(Func<T, ResultOrError<TOut, E>> next)
        => Value is E error ? error : next((T)Value!);

    public async Task<ResultOrError<TOut, E>> Then<TOut>(Func<T, Task<ResultOrError<TOut, E>>> next)
        => Value is E error ? error : await next((T)Value!);
}
