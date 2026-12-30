using Microsoft.JSInterop;

namespace Chaos.Web.Infrastructure;

internal static class JsModule
{
    public static async Task<IJSObjectReference?> ImportAsync(IJSRuntime js, string asset)
    {
        ArgumentNullException.ThrowIfNull(js);

        try
        {
            return await js.InvokeAsync<IJSObjectReference>("import", ModulePath.Of(asset)).ConfigureAwait(false);
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
    }

    public static async Task<IJSObjectReference?> AttachAsync(IJSObjectReference? module, params object?[] arguments)
    {
        if (module is null)
        {
            return null;
        }

        try
        {
            return await module.InvokeAsync<IJSObjectReference>("attach", arguments).ConfigureAwait(false);
        }
        catch (JSDisconnectedException)
        {
            return null;
        }
    }

    public static async Task ApplyAsync<T>(IJSObjectReference? client, IReadOnlyList<T> batch, CancellationToken cancellationToken)
    {
        if (client is null)
        {
            throw new InvalidOperationException("The module is not attached.");
        }

        try
        {
            await client.InvokeVoidAsync("apply", cancellationToken, batch).ConfigureAwait(false);
        }
        catch (JSDisconnectedException)
        {
        }
    }
}
