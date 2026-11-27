namespace Ateleris.NET.FlowControl.Tests;

internal static class ResultAssert
{
    public static void HasValue<T, E>(ResultOrError<T, E> result, T expected)
        where E : Error
        => Assert.That(result.Value, Is.EqualTo(expected));

    public static void HasError<T, E>(ResultOrError<T, E> result, E expected)
        where E : Error
        => Assert.That(result.Value, Is.SameAs(expected));
}
