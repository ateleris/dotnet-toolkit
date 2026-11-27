namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class ResultOrErrorTests
{
    private static ResultOrError<int, TestError> Ok(int value) => value;

    private static ResultOrError<int, TestError> Fail(TestError error) => error;

    private static Task<ResultOrError<int, TestError>> OkAsync(int value) => Task.FromResult(Ok(value));

    private static ResultOrError<string, TestError> Describe(int value) => $"#{value}";

    [Test]
    public void FromValue_HoldsValue()
    {
        ResultOrError<int, TestError> result = 42;

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public void FromError_HoldsError()
    {
        var expected = new TestError { Message = "boom" };
        ResultOrError<int, TestError> result = expected;

        ResultAssert.HasError(result, expected);
    }

    [Test]
    public void FromReferenceTypeValue_HoldsSameInstance()
    {
        var list = new List<string> { "a" };
        ResultOrError<List<string>, TestError> result = list;

        Assert.That(result.Value, Is.SameAs(list));
    }

    [Test]
    public void FromNullValue_WithNullableT_IsASuccess()
    {
        ResultOrError<string?, TestError> result = (string?)null;

        ResultAssert.HasValue(result, null);
    }

    [Test]
    public void FromSuccess_HoldsSuccess()
    {
        ResultOrError<Success, TestError> result = new Success();

        ResultAssert.HasValue(result, new Success());
    }

    [Test]
    public void BaseErrorType_PreservesConcreteErrorType()
    {
        ResultOrError<int, Error> result = new NotFoundError { Message = "missing" };

        Assert.That(result is NotFoundError { Message: "missing" }, Is.True);
    }

    [Test]
    public void PatternMatching_DistinguishesCases()
    {
        ResultOrError<int, TestError> ok = 7;
        ResultOrError<int, TestError> failed = new TestError();

        Assert.Multiple(() =>
        {
            Assert.That(ok is int, Is.True);
            Assert.That(ok is TestError, Is.False);
            Assert.That(failed is TestError, Is.True);
            Assert.That(failed is int, Is.False);
        });
    }

    [Test]
    public void PatternMatching_SwitchSelectsCase()
    {
        static string Show(ResultOrError<int, TestError> r) => r switch
        {
            int v => $"value {v}",
            TestError e => $"error {e.Message}",
        };

        Assert.Multiple(() =>
        {
            Assert.That(Show(Ok(3)), Is.EqualTo("value 3"));
            Assert.That(Show(Fail(new TestError { Message = "x" })), Is.EqualTo("error x"));
        });
    }

    [Test]
    public void Then_Sync_OnValue_InvokesNextWithValue()
    {
        var result = Ok(21).Then(x => Ok(x * 2));

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public void Then_Sync_CanChangeValueType()
    {
        var result = Ok(7).Then(Describe);

        ResultAssert.HasValue(result, "#7");
    }

    [Test]
    public void Then_Sync_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = Fail(expected).Then(x =>
        {
            called = true;
            return Ok(x);
        });

        Assert.That(called, Is.False);
        ResultAssert.HasError(result, expected);
    }

    [Test]
    public void Then_Sync_NextReturningError_IsPropagated()
    {
        var expected = new TestError();

        var result = Ok(1).Then(_ => Fail(expected));

        ResultAssert.HasError(result, expected);
    }

    [Test]
    public void Then_Sync_NullValueWithNullableT_IsPassedToNext()
    {
        ResultOrError<string?, TestError> start = (string?)null;
        var called = false;

        var result = start.Then(v =>
        {
            called = true;
            return (ResultOrError<bool, TestError>)(v is null);
        });

        Assert.That(called, Is.True);
        ResultAssert.HasValue(result, true);
    }

    [Test]
    public async Task Then_Async_OnValue_InvokesNextWithValue()
    {
        var result = await Ok(21).Then(x => OkAsync(x * 2));

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public async Task Then_Async_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = await Fail(expected).Then(x =>
        {
            called = true;
            return OkAsync(x);
        });

        Assert.That(called, Is.False);
        ResultAssert.HasError(result, expected);
    }

    [Test]
    public async Task Then_Async_NullValueWithNullableT_IsPassedToNext()
    {
        ResultOrError<string?, TestError> start = (string?)null;

        var result = await start.Then(v => Task.FromResult<ResultOrError<bool, TestError>>(v is null));

        ResultAssert.HasValue(result, true);
    }

    [Test]
    public void ToSuccess_OnValue_ReturnsSuccess()
    {
        var result = Ok(5).ToSuccess();

        ResultAssert.HasValue(result, new Success());
    }

    [Test]
    public void ToSuccess_OnError_PropagatesError()
    {
        var expected = new TestError();

        var result = Fail(expected).ToSuccess();

        ResultAssert.HasError(result, expected);
    }

    [Test]
    public async Task Match_OnValue_InvokesOnlyOnSuccess()
    {
        int? seenValue = null;
        TestError? seenError = null;

        await Ok(9).Match(
            v =>
            {
                seenValue = v;
                return Task.CompletedTask;
            },
            e =>
            {
                seenError = e;
                return Task.CompletedTask;
            });

        Assert.Multiple(() =>
        {
            Assert.That(seenValue, Is.EqualTo(9));
            Assert.That(seenError, Is.Null);
        });
    }

    [Test]
    public async Task Match_OnError_InvokesOnlyOnError()
    {
        var expected = new TestError();
        int? seenValue = null;
        TestError? seenError = null;

        await Fail(expected).Match(
            v =>
            {
                seenValue = v;
                return Task.CompletedTask;
            },
            e =>
            {
                seenError = e;
                return Task.CompletedTask;
            });

        Assert.Multiple(() =>
        {
            Assert.That(seenValue, Is.Null);
            Assert.That(seenError, Is.SameAs(expected));
        });
    }
}
