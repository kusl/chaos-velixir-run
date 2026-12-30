using Chaos.Web.Infrastructure;
using Microsoft.JSInterop;

namespace Chaos.Web.Tests;

public sealed class JsModuleTests
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ImportsAttachesAndApplies()
    {
        var calls = new List<(string Name, object?[] Arguments)>();
        var js = new FakeJs((name, arguments) => calls.Add((name, arguments)));
        IReadOnlyList<int> batch = [1, 2, 3];

        var module = await JsModule.ImportAsync(js, "Components/App.razor.js");
        var client = await JsModule.AttachAsync(module, "canvas", "island");
        await JsModule.ApplyAsync(client, batch, Cancellation);

        Assert.Equal(["import", "attach", "apply"], calls.Select(call => call.Name));
        Assert.Equal(["./Components/App.razor.js"], calls[0].Arguments);
        Assert.Equal(["canvas", "island"], calls[1].Arguments);
        Assert.Same(batch, Assert.Single(calls[2].Arguments));
    }

    [Fact]
    public async Task ADisconnectedCircuitIsNotAnError()
    {
        var js = new FakeJs((_, _) => throw new JSDisconnectedException("gone"));

        Assert.Null(await JsModule.ImportAsync(js, "Components/App.razor.js"));
        Assert.Null(await JsModule.AttachAsync(null));
        Assert.Null(await JsModule.AttachAsync(js));
        await JsModule.ApplyAsync(js, [1], Cancellation);
    }

    [Fact]
    public async Task OtherFailuresReachTheCaller()
    {
        var js = new FakeJs((_, _) => throw new JSException("broken"));

        await Assert.ThrowsAsync<JSException>(() => JsModule.ImportAsync(js, "Components/App.razor.js"));
        await Assert.ThrowsAsync<JSException>(() => JsModule.AttachAsync(js));
        await Assert.ThrowsAsync<JSException>(() => JsModule.ApplyAsync(js, [1], Cancellation));
        await Assert.ThrowsAsync<InvalidOperationException>(() => JsModule.ApplyAsync(null, [1], Cancellation));
    }

    private sealed class FakeJs(Action<string, object?[]> called) : IJSRuntime, IJSObjectReference
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args)
        {
            called(identifier, args ?? []);
            return ValueTask.FromResult(this is TValue value ? value : default!);
        }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args)
        {
            called(identifier, args ?? []);
            return ValueTask.FromResult(this is TValue value ? value : default!);
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
