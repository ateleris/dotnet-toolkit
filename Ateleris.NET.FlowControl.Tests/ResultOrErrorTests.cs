namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class ResultOrErrorTests
{
    private static ResultOrError<int, TestError> Ok(int value) => value;

    private static ResultOrError<int, TestError> Fail(TestError error) => error;

    private static Task<ResultOrError<int, TestError>> OkAsync(int value) => Task.FromResult(Ok(value));

    private static ResultOrError<string, TestError> Describe(int value) => $"#{value}";

    [Test]
    public void Deconstruct_Value_YieldsValueAndNoError()
    {
        ResultOrError<int, TestError> result = 42;

        var (value, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public void Deconstruct_Error_YieldsErrorAndDefaultValue()
    {
        var expected = new TestError { Message = "boom" };
        ResultOrError<int, TestError> result = expected;

        var (value, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(default(int)));
            Assert.That(error, Is.SameAs(expected));
        });
    }

    [Test]
    public void Deconstruct_ReferenceTypeValue_YieldsSameInstance()
    {
        var list = new List<string> { "a" };
        ResultOrError<List<string>, TestError> result = list;

        var (value, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.SameAs(list));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public void Deconstruct_ReferenceTypeError_YieldsNullValue()
    {
        ResultOrError<string, TestError> result = new TestError();

        var (value, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.Null);
            Assert.That(error, Is.Not.Null);
        });
    }

    [Test]
    public void AsError_Value_ReturnsNull()
    {
        ResultOrError<string, TestError> result = "ok";

        Assert.That(result.AsError(), Is.Null);
    }

    [Test]
    public void AsError_Error_ReturnsError()
    {
        var expected = new TestError();
        ResultOrError<string, TestError> result = expected;

        Assert.That(result.AsError(), Is.SameAs(expected));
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
    public void BaseErrorType_PreservesConcreteErrorType()
    {
        ResultOrError<int, Error> result = new NotFoundError { Message = "missing" };

        var (_, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(error, Is.InstanceOf<NotFoundError>());
            Assert.That(error!.Message, Is.EqualTo("missing"));
        });
    }

    [Test]
    public void SuccessValue_DeconstructsAsSuccess()
    {
        ResultOrError<Success, TestError> result = new Success();

        var (value, error) = result;

        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(new Success()));
            Assert.That(error, Is.Null);
        });
    }

    // ---- Then: sync continuation ----

    [Test]
    public void Then_Sync_OnValue_InvokesNextWithValue()
    {
        var result = Ok(21).Then(x => Ok(x * 2));

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public void Then_Sync_CanChangeValueType()
    {
        ResultOrError<string, TestError> result = Ok(7).Then(Describe);

        var (value, _) = result;
        Assert.That(value, Is.EqualTo("#7"));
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

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public void Then_Sync_NextReturningError_IsPropagated()
    {
        var expected = new TestError();

        var result = Ok(1).Then(_ => Fail(expected));

        Assert.That(result.AsError(), Is.SameAs(expected));
    }

    // ---- Then: async continuation ----

    [Test]
    public async Task Then_Async_OnValue_InvokesNextWithValue()
    {
        var result = await Ok(21).Then(x => OkAsync(x * 2));

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42));
            Assert.That(error, Is.Null);
        });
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

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    // ---- ToSuccess ----

    [Test]
    public void ToSuccess_OnValue_ReturnsSuccess()
    {
        var result = Ok(5).ToSuccess();

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(new Success()));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public void ToSuccess_OnError_PropagatesError()
    {
        var expected = new TestError();

        var result = Fail(expected).ToSuccess();

        Assert.That(result.AsError(), Is.SameAs(expected));
    }

    // ---- Match ----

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
