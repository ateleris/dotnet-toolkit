namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class SuccessExtensionsTests
{
    private static ResultOrError<Success, TestError> Succeeded() => new Success();

    private static ResultOrError<Success, TestError> Failed(TestError error) => error;

    private static Task<ResultOrError<Success, TestError>> SucceededAsync() => Task.FromResult(Succeeded());

    private static Task<ResultOrError<Success, TestError>> FailedAsync(TestError error) =>
        Task.FromResult(Failed(error));

    private static ResultOrError<int, TestError> Ok(int value) => value;

    private static Task<ResultOrError<int, TestError>> OkAsync(int value) => Task.FromResult(Ok(value));

    private static void AssertValue<T>(ResultOrError<T, TestError> result, T expected)
    {
        var (value, error) = result;
        Assert.Multiple(() =>
        {
            Assert.That(value, Is.EqualTo(expected));
            Assert.That(error, Is.Null);
        });
    }

    // ---- OnError ----

    [Test]
    public async Task OnError_OnSuccess_DoesNotInvokeCallbackAndReturnsSuccess()
    {
        var called = false;

        var result = await SucceededAsync().OnError(_ =>
        {
            called = true;
            return Task.CompletedTask;
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.Null);
        });
    }

    [Test]
    public async Task OnError_OnError_InvokesCallbackAndReturnsSameError()
    {
        var expected = new TestError();
        TestError? seen = null;

        var result = await FailedAsync(expected).OnError(e =>
        {
            seen = e;
            return Task.CompletedTask;
        });

        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.SameAs(expected));
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task OnError_AwaitsCallbackBeforeReturning()
    {
        var completed = false;

        await FailedAsync(new TestError()).OnError(async _ =>
        {
            await Task.Yield();
            completed = true;
        });

        Assert.That(completed, Is.True);
    }

    // ---- Then: Func<Task<ResultOrError<T, E>>> ----

    [Test]
    public async Task Then_SyncSource_AsyncResultNext_OnSuccess_ReturnsNextResult()
    {
        ResultOrError<int, TestError> result = await Succeeded().Then(() => OkAsync(5));

        AssertValue(result, 5);
    }

    [Test]
    public async Task Then_SyncSource_AsyncResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await Failed(expected).Then(() =>
        {
            called = true;
            return OkAsync(5);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_AsyncSource_AsyncResultNext_OnSuccess_ReturnsNextResult()
    {
        ResultOrError<int, TestError> result = await SucceededAsync().Then(() => OkAsync(5));

        AssertValue(result, 5);
    }

    [Test]
    public async Task Then_AsyncSource_AsyncResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return OkAsync(5);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    // ---- Then: Func<ResultOrError<T, E>> ----

    [Test]
    public void Then_SyncSource_ResultNext_OnSuccess_ReturnsNextResult()
    {
        ResultOrError<int, TestError> result = Succeeded().Then(() => Ok(5));

        AssertValue(result, 5);
    }

    [Test]
    public void Then_SyncSource_ResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = Failed(expected).Then(() =>
        {
            called = true;
            return Ok(5);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public void Then_SyncSource_ResultNext_NextReturningError_IsPropagated()
    {
        var expected = new TestError();

        var result = Succeeded().Then(() => Failed(expected));

        Assert.That(result.AsError(), Is.SameAs(expected));
    }

    [Test]
    public async Task Then_AsyncSource_ResultNext_OnSuccess_ReturnsNextResult()
    {
        ResultOrError<int, TestError> result = await SucceededAsync().Then(() => Ok(5));

        AssertValue(result, 5);
    }

    [Test]
    public async Task Then_AsyncSource_ResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return Ok(5);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    // ---- Then: Func<Task<T>> ----

    [Test]
    public async Task Then_SyncSource_AsyncValueNext_OnSuccess_WrapsValue()
    {
        ResultOrError<string, TestError> result = await Succeeded().Then(() => Task.FromResult("done"));

        AssertValue(result, "done");
    }

    [Test]
    public async Task Then_SyncSource_AsyncValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await Failed(expected).Then(() =>
        {
            called = true;
            return Task.FromResult("done");
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_AsyncSource_AsyncValueNext_OnSuccess_WrapsValue()
    {
        ResultOrError<string, TestError> result = await SucceededAsync().Then(() => Task.FromResult("done"));

        AssertValue(result, "done");
    }

    [Test]
    public async Task Then_AsyncSource_AsyncValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return Task.FromResult("done");
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    // ---- Then: Func<T> ----

    [Test]
    public void Then_SyncSource_ValueNext_OnSuccess_WrapsValue()
    {
        ResultOrError<string, TestError> result = Succeeded().Then(() => "done");

        AssertValue(result, "done");
    }

    [Test]
    public void Then_SyncSource_ValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = Failed(expected).Then(() =>
        {
            called = true;
            return "done";
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_AsyncSource_ValueNext_OnSuccess_WrapsValue()
    {
        ResultOrError<string, TestError> result = await SucceededAsync().Then(() => "done");

        AssertValue(result, "done");
    }

    [Test]
    public async Task Then_AsyncSource_ValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return "done";
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.AsError(), Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_SuccessChain_RunsStepsInOrder()
    {
        var steps = new List<int>();

        var result = await SucceededAsync()
            .Then(() =>
            {
                steps.Add(1);
                return Succeeded();
            })
            .Then(() =>
            {
                steps.Add(2);
                return SucceededAsync();
            })
            .Then(() =>
            {
                steps.Add(3);
                return 42;
            });

        Assert.That(steps, Is.EqualTo(new[] { 1, 2, 3 }));
        AssertValue(result, 42);
    }

    // ---- Match on ResultOrError<Success, E> ----

    [Test]
    public void Match_Sync_OnSuccess_InvokesOnSuccess()
    {
        var output = Succeeded().Match(() => "ok", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public void Match_Sync_OnError_InvokesOnError()
    {
        var output = Failed(new TestError { Message = "x" }).Match(() => "ok", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncSuccessHandler_OnSuccess_InvokesOnSuccess()
    {
        var output = await Succeeded().Match(() => Task.FromResult("ok"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task Match_AsyncSuccessHandler_OnError_InvokesOnError()
    {
        var output = await Failed(new TestError { Message = "x" })
            .Match(() => Task.FromResult("ok"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncErrorHandler_OnSuccess_InvokesOnSuccess()
    {
        var output = await Succeeded().Match(() => "ok", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task Match_AsyncErrorHandler_OnError_InvokesOnError()
    {
        var output = await Failed(new TestError { Message = "x" })
            .Match(() => "ok", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task Match_AsyncHandlers_OnSuccess_InvokesOnSuccess()
    {
        var output = await Succeeded()
            .Match(() => Task.FromResult("ok"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task Match_AsyncHandlers_OnError_InvokesOnError()
    {
        var output = await Failed(new TestError { Message = "x" })
            .Match(() => Task.FromResult("ok"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }

    // ---- Match on Task<ResultOrError<Success, E>> ----

    [Test]
    public async Task MatchTask_Sync_OnSuccess_InvokesOnSuccess()
    {
        var output = await SucceededAsync().Match(() => "ok", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task MatchTask_Sync_OnError_InvokesOnError()
    {
        var output = await FailedAsync(new TestError { Message = "x" }).Match(() => "ok", e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task MatchTask_AsyncSuccessHandler_OnSuccess_InvokesOnSuccess()
    {
        var output = await SucceededAsync().Match(() => Task.FromResult("ok"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task MatchTask_AsyncSuccessHandler_OnError_InvokesOnError()
    {
        var output = await FailedAsync(new TestError { Message = "x" })
            .Match(() => Task.FromResult("ok"), e => $"error {e.Message}");

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task MatchTask_AsyncErrorHandler_OnSuccess_InvokesOnSuccess()
    {
        var output = await SucceededAsync().Match(() => "ok", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task MatchTask_AsyncErrorHandler_OnError_InvokesOnError()
    {
        var output = await FailedAsync(new TestError { Message = "x" })
            .Match(() => "ok", e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }

    [Test]
    public async Task MatchTask_AsyncHandlers_OnSuccess_InvokesOnSuccess()
    {
        var output = await SucceededAsync()
            .Match(() => Task.FromResult("ok"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("ok"));
    }

    [Test]
    public async Task MatchTask_AsyncHandlers_OnError_InvokesOnError()
    {
        var output = await FailedAsync(new TestError { Message = "x" })
            .Match(() => Task.FromResult("ok"), e => Task.FromResult($"error {e.Message}"));

        Assert.That(output, Is.EqualTo("error x"));
    }
}
