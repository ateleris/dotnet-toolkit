# dotnet-toolkit

## Ateleris.NET.FlowControl

`Result<T, E>` holds either a value of type `T` or an error of type `E`. The value is available through `Output` and through an implicit conversion to `T`, and both throw when the result holds an error. Check for the error first, then use the value:

```csharp
var result = await CountRows(ct);
if (result is Error err)
{
    return err;
}

int rowCount = result;
string text = result.Output.ToString();
```

The compiler does not enforce that order, so always reference `Ateleris.NET.FlowControl.Analyzers` together with `Ateleris.NET.FlowControl`. It turns an unchecked use of the value into a compile error:

```xml
<ProjectReference Include="..\dotnet-toolkit\Ateleris.NET.FlowControl\Ateleris.NET.FlowControl.csproj" />
<ProjectReference Include="..\dotnet-toolkit\Ateleris.NET.FlowControl.Analyzers\Ateleris.NET.FlowControl.Analyzers.csproj" OutputItemType="Analyzer" ReferenceOutputAssembly="false" />
```

| Rule | Reported when |
| --- | --- |
| ATFC001 | The value of a `Result<T, E>` variable is used without a preceding error check. |
| ATFC002 | The value of a `Result<T, E>` that is not stored in a variable is used, e.g. `int rowCount = await CountRows(ct);`. |

An error check is an `if (result is Error err)` statement, with or without the `err` name, that

- comes before the use, in the same block or an enclosing one,
- always exits (`return`, `throw`, `continue` or `break`),
- tests for a type that covers every error the result can hold (`is DbError` is not enough for a `Result<int, Error>`), and
- is not followed by a reassignment of the variable before the use.

Using the value means reading `Output`, converting implicitly, or casting explicitly with `(int)result`.
