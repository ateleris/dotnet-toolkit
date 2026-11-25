namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class ResultOrErrorExtensionsTests
{
    private static ResultOrError<int, TestError> Ok(int value) => value;

    private static Task<ResultOrError<int, TestError>> OkAsync(int value) => Task.FromResult(Ok(value));

    private static Task<ResultOrError<int, TestError>> FailAsync(TestError error) =>
        Task.FromResult<ResultOrError<int, TestError>>(error);

    // ---- Then: async source, sync continuation ----

    [Test]
    public async Task Then_AsyncSync_OnValue_InvokesNextWithValue()
    {
        var result = await OkAsync(21).Then(x => Ok(x * 2));

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public async Task Then_AsyncSync_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailAsync(expected).Then(x =>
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

    // ---- Then: async source, async continuation ----

    [Test]
    public async Task Then_AsyncAsync_OnValue_InvokesNextWithValue()
    {
        var result = await OkAsync(21).Then(x => OkAsync(x * 2));

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(42));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public async Task Then_AsyncAsync_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailAsync(expected).Then(x =>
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

    [Test]
    public async Task Then_Chain_StopsAtFirstError()
    {
        var expected = new TestError { Message = "step 2 failed" };
        var steps = new List<string>();

        var result = await OkAsync(1)
            .Then(x =>
            {
                steps.Add("step1");
                return Ok(x + 1);
            })
            .Then(_ =>
            {
                steps.Add("step2");
                return FailAsync(expected);
            })
            .Then(x =>
            {
                steps.Add("step3");
                return Ok(x + 1);
            });

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(new[] { "step1", "step2" }));
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_WithBaseErrorType_PropagatesConcreteError()
    {
        ResultOrError<int, Error> start = 1;

        var result = await start
            .Then(_ => Task.FromResult<ResultOrError<int, Error>>(new NotFoundError()))
            .Then(x => (ResultOrError<int, Error>)(x + 1));

        Assert.That(result.AsError(), Is.InstanceOf<NotFoundError>());
    }

    // ---- ToSuccess ----

    [Test]
    public async Task ToSuccess_OnValue_ReturnsSuccess()
    {
        var result = await OkAsync(5).ToSuccess();

        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(new Success()));
            Assert.That(error, Is.Null);
        });
    }

    [Test]
    public async Task ToSuccess_OnError_PropagatesError()
    {
        var expected = new TestError();

        var result = await FailAsync(expected).ToSuccess();

        Assert.That(result.AsError(), Is.SameAs(expected));
    }

    // ---- Match ----

    [Test]
    public async Task Match_SyncHandlers_OnValue_InvokesOnSuccess()
    {
        var output = await OkAsync(3).Match(v => $"value {v}", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("value 3"));
    }

    [Test]
    public async Task Match_SyncHandlers_OnError_InvokesOnError()
    {
        var output = await FailAsync(new TestError { Message = "x" })
            .Match(v => $"value {v}", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncSuccessHandler_OnValue_InvokesOnSuccess()
    {
        var output = await OkAsync(3).Match(v => Task.FromResult($"value {v}"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("value 3"));
    }

    [Test]
    public async Task Match_AsyncSuccessHandler_OnError_InvokesOnError()
    {
        var output = await FailAsync(new TestError { Message = "x" })
            .Match(v => Task.FromResult($"value {v}"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncErrorHandler_OnValue_InvokesOnSuccess()
    {
        var output = await OkAsync(3).Match(v => $"value {v}", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("value 3"));
    }

    [Test]
    public async Task Match_AsyncErrorHandler_OnError_InvokesOnError()
    {
        var output = await FailAsync(new TestError { Message = "x" })
            .Match(v => $"value {v}", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncHandlers_OnValue_InvokesOnSuccess()
    {
        var output = await OkAsync(3)
            .Match(v => Task.FromResult($"value {v}"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("value 3"));
    }

    [Test]
    public async Task Match_AsyncHandlers_OnError_InvokesOnError()
    {
        var output = await FailAsync(new TestError { Message = "x" })
            .Match(v => Task.FromResult($"value {v}"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }
}
