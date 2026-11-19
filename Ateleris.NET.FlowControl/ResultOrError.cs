using System;

namespace Ateleris.NET.FlowControl;

public readonly union ResultOrError<T, E>(T, E) where E : Error?
{
    [Obsolete("Return a result or an Error", error: true)]
    public ResultOrError() : this(default(T)!) { }

    public readonly void Deconstruct(out T? value, out E? error)
    {
        error = Value as E;
        value = Value is T t && error is null ? t : default;
    }

    public E? AsError() => Value as E;
}
