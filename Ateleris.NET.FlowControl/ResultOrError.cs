using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace Ateleris.NET.FlowControl;

public readonly union ResultOrError<T, E>(T, E) where E : Error
{
    [Obsolete("Return a result or an Error", error: true)]
    public ResultOrError() : this(default(T)!) { }

    public void Deconstruct(out T? value, out E? error)
    {
        error = Value as E;
        value = Value is T t && error is null ? t : default;
    }

    public E? AsError() => Value as E;

    // TODO this can be done better?
    public ResultOrError<Success, E> ToSuccess()
    {
        var (_, error) = this;
        if (error is not null)
        {
            return error;
        }

        return new Success();
    }

    public Task Match(Func<T, Task> onSuccess, Func<E, Task> onError)
    {
        var (value, error) = this;
        return error is null ? onSuccess(value!) : onError(error);
    }

    public ResultOrError<TOut, E> Then<TOut>(Func<T, ResultOrError<TOut, E>> next)
    {
        var (value, error) = this;
        if (error is not null)
        {
            return error;
        }
        Debug.Assert(value is not null);

        return next(value);
    }

    public async Task<ResultOrError<TOut, E>> Then<TOut>(Func<T, Task<ResultOrError<TOut, E>>> next) 
    {
        var (value, error) = this;
        if (error is not null)
        {
            return error;
        }
        Debug.Assert(value is not null);

        return await next(value);
    }
}
