namespace Ateleris.NET.FlowControl.Tests;

[TestFixture]
public class ResultExtensionsTests
{
    private static Result<int, TestError> Ok(int value) => value;

    private static Task<Result<int, TestError>> OkAsync(int value) => Task.FromResult(Ok(value));

    private static Task<Result<int, TestError>> FailAsync(TestError error) =>
        Task.FromResult<Result<int, TestError>>(error);

    private static Result<TestError> Succeeded() => new Success();

    private static Result<TestError> Failed(TestError error) => error;

    private static Task<Result<TestError>> SucceededAsync() => Task.FromResult(Succeeded());

    private static Task<Result<TestError>> FailedAsync(TestError error) => Task.FromResult(Failed(error));

    [Test]
    public async Task Then_AsyncSync_OnValue_InvokesNextWithValue()
    {
        var result = await OkAsync(21).Then(x => Ok(x * 2));

        ResultAssert.HasValue(result, 42);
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
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_AsyncAsync_OnValue_InvokesNextWithValue()
    {
        var result = await OkAsync(21).Then(x => OkAsync(x * 2));

        ResultAssert.HasValue(result, 42);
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
            Assert.That(result.Value, Is.SameAs(expected));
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
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_WithBaseErrorType_PropagatesConcreteError()
    {
        Result<int, Error> start = 1;

        var result = await start
            .Then(_ => Task.FromResult<Result<int, Error>>(new NotFoundError()))
            .Then(x => (Result<int, Error>)(x + 1));

        Assert.That(result.Value, Is.InstanceOf<NotFoundError>());
    }

    [Test]
    public async Task Then_AsyncSource_NoValueNext_OnValue_InvokesNextWithValue()
    {
        var seen = 0;

        var result = await OkAsync(21).Then(x =>
        {
            seen = x;
            return Succeeded();
        });

        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(21));
            Assert.That(result.Value, Is.EqualTo(new Success()));
        });
    }

    [Test]
    public async Task Then_AsyncSource_NoValueNext_NextReturningError_IsPropagated()
    {
        var expected = new TestError();

        var result = await OkAsync(21).Then(_ => Failed(expected));

        Assert.That(result.Value, Is.SameAs(expected));
    }

    [Test]
    public async Task Then_AsyncSource_NoValueNext_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailAsync(expected).Then(_ =>
        {
            called = true;
            return Succeeded();
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_AsyncSource_AsyncNoValueNext_OnValue_InvokesNextWithValue()
    {
        var seen = 0;

        var result = await OkAsync(21).Then(x =>
        {
            seen = x;
            return SucceededAsync();
        });

        Assert.Multiple(() =>
        {
            Assert.That(seen, Is.EqualTo(21));
            Assert.That(result.Value, Is.EqualTo(new Success()));
        });
    }

    [Test]
    public async Task Then_AsyncSource_AsyncNoValueNext_NextReturningError_IsPropagated()
    {
        var expected = new TestError();

        var result = await OkAsync(21).Then(_ => FailedAsync(expected));

        Assert.That(result.Value, Is.SameAs(expected));
    }

    [Test]
    public async Task Then_AsyncSource_AsyncNoValueNext_OnError_ShortCircuitsAndPropagatesError()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailAsync(expected).Then(_ =>
        {
            called = true;
            return SucceededAsync();
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_NoValueNext_OnSuccess_ReturnsNextResult()
    {
        var expected = new TestError();

        var result = await SucceededAsync().Then(() => Failed(expected));

        Assert.That(result.Value, Is.SameAs(expected));
    }

    [Test]
    public async Task Then_NoValueSource_NoValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return Succeeded();
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_AsyncNoValueNext_OnSuccess_ReturnsNextResult()
    {
        var expected = new TestError();

        var result = await SucceededAsync().Then(() => FailedAsync(expected));

        Assert.That(result.Value, Is.SameAs(expected));
    }

    [Test]
    public async Task Then_NoValueSource_AsyncNoValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return SucceededAsync();
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_ResultNext_OnSuccess_ReturnsNextResult()
    {
        var result = await SucceededAsync().Then(() => Ok(42));

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public async Task Then_NoValueSource_ResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return Ok(42);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_AsyncResultNext_OnSuccess_ReturnsNextResult()
    {
        var result = await SucceededAsync().Then(() => OkAsync(42));

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public async Task Then_NoValueSource_AsyncResultNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return OkAsync(42);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_ValueNext_OnSuccess_WrapsValue()
    {
        var result = await SucceededAsync().Then(() => 42);

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public async Task Then_NoValueSource_ValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return 42;
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueSource_AsyncValueNext_OnSuccess_WrapsValue()
    {
        var result = await SucceededAsync().Then(() => Task.FromResult(42));

        ResultAssert.HasValue(result, 42);
    }

    [Test]
    public async Task Then_NoValueSource_AsyncValueNext_OnError_ShortCircuits()
    {
        var expected = new TestError();
        var called = false;

        var result = await FailedAsync(expected).Then(() =>
        {
            called = true;
            return Task.FromResult(42);
        });

        Assert.Multiple(() =>
        {
            Assert.That(called, Is.False);
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task Then_NoValueChain_StopsAtFirstError()
    {
        var expected = new TestError { Message = "step 2 failed" };
        var steps = new List<string>();

        var result = await SucceededAsync()
            .Then(() =>
            {
                steps.Add("step1");
                return SucceededAsync();
            })
            .Then(() =>
            {
                steps.Add("step2");
                return Failed(expected);
            })
            .Then(() =>
            {
                steps.Add("step3");
                return SucceededAsync();
            });

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(new[] { "step1", "step2" }));
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task OnError_NoValueSource_OnSuccess_DoesNotInvokeCallbackAndReturnsSuccess()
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
            Assert.That(result.Value, Is.EqualTo(new Success()));
        });
    }

    [Test]
    public async Task OnError_NoValueSource_OnError_InvokesCallbackAndReturnsSameError()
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
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task OnError_NoValueSource_AwaitsCallbackBeforeReturning()
    {
        var completed = false;

        _ = await FailedAsync(new TestError()).OnError(async _ =>
        {
            await Task.Yield();
            completed = true;
        });

        Assert.That(completed, Is.True);
    }

    [Test]
    public async Task OnError_NoValueSource_FollowedByThen_InvokesCallbackAndSkipsNext()
    {
        var expected = new TestError();
        var steps = new List<string>();

        var result = await FailedAsync(expected)
            .OnError(_ =>
            {
                steps.Add("onError");
                return SucceededAsync();
            })
            .Then(() =>
            {
                steps.Add("next");
                return SucceededAsync();
            });

        Assert.Multiple(() =>
        {
            Assert.That(steps, Is.EqualTo(new[] { "onError" }));
            Assert.That(result.Value, Is.SameAs(expected));
        });
    }

    [Test]
    public async Task ToSuccess_OnValue_ReturnsSuccess()
    {
        var result = await OkAsync(5).ToSuccess();

        ResultAssert.HasValue(result, new Success());
    }

    [Test]
    public async Task ToSuccess_OnError_PropagatesError()
    {
        var expected = new TestError();

        var result = await FailAsync(expected).ToSuccess();

        Assert.That(result.Value, Is.SameAs(expected));
    }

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
