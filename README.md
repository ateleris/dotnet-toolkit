# dotnet-toolkit

## Ateleris.NET.FlowControl

`Result<T, E>` holds either a value of type `T` or an error of type `E`. The value is available through `Val` and through an implicit conversion to `T`, and both throw when the result holds an error. Check for the error first and return it through `Err`, then use the value:

```csharp
var result = await CountRows(ct);
if (result is Error)
{
    return result.Err;
}

int rowCount = result;
string text = result.Val.ToString();
```

The implicit conversion only applies when the target is a class or struct. C# never uses it for an interface such as `IReadOnlyList<T>`, and a result passed where `object` is expected is passed as the result itself, so use `Val` there.

The compiler does not enforce that order, so always reference `Ateleris.NET.FlowControl.Analyzers` together with `Ateleris.NET.FlowControl`. It turns an unchecked use of the value into a compile error:

```xml
<ProjectReference Include="..\dotnet-toolkit\Ateleris.NET.FlowControl\Ateleris.NET.FlowControl.csproj" />
<ProjectReference Include="..\dotnet-toolkit\Ateleris.NET.FlowControl.Analyzers\Ateleris.NET.FlowControl.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

| Rule | Reported when |
| --- | --- |
| ATFC001 | The value of a `Result<T, E>` variable is used without a preceding error check. |
| ATFC002 | The value of a `Result<T, E>` that is not stored in a variable is used, e.g. `int rowCount = await CountRows(ct);`. |

An error check is an `if (result is Error)` statement, with or without a name for the error, that

- comes before the use, in the same block or an enclosing one,
- always exits (`return`, `throw`, `continue` or `break`),
- tests for a type that covers every error the result can hold (`is DbError` is not enough for a `Result<int, Error>`), and
- is not followed by a reassignment of the variable before the use.

The value may also be used in the `else` branch of an `if (result is Error)` that does not exit, as long as the variable is not reassigned anywhere in that branch:

```csharp
if (result is Error err)
{
    logger.LogWarning("{Error}", err.Message);
}
else
{
    total += result.Val;
}
```

Using the value means reading `Val`, converting implicitly, or casting explicitly with `(int)result`.
