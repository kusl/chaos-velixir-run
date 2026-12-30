using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Chaos.E2E;

public sealed class CanvasTests(BrowserFixture browser) : IClassFixture<BrowserFixture>
{
    private const float ResetCooldown = 1100;

    private const string Ink = """
        ([x, y]) => {
            const canvas = document.querySelector('canvas.paper');
            const pixel = canvas.getContext('2d').getImageData(Math.floor(x * canvas.width), Math.floor(y * canvas.height), 1, 1).data;
            return pixel[3] > 0;
        }
        """;

    private const string Blank = """
        ([x, y]) => {
            const canvas = document.querySelector('canvas.paper');
            const pixel = canvas.getContext('2d').getImageData(Math.floor(x * canvas.width), Math.floor(y * canvas.height), 1, 1).data;
            return pixel[3] === 0;
        }
        """;

    [Fact]
    public async Task StrokesReachEveryoneAndResetClearsThem()
    {
        await using var firstContext = await browser.NewContextAsync();
        await using var secondContext = await browser.NewContextAsync();
        var artist = await OpenCanvasAsync(firstContext);
        var viewer = await OpenCanvasAsync(secondContext);

        var box = await artist.Locator("canvas.paper").BoundingBoxAsync() ?? throw new InvalidOperationException("The canvas has no size.");
        await artist.Mouse.MoveAsync(box.X + (box.Width * 0.2f), box.Y + (box.Height * 0.2f));
        await artist.Mouse.DownAsync();
        await artist.Mouse.MoveAsync(box.X + (box.Width * 0.8f), box.Y + (box.Height * 0.8f), new() { Steps = 25 });
        await artist.Mouse.UpAsync();

        var centre = new[] { 0.5, 0.5 };
        await viewer.WaitForFunctionAsync(Ink, centre);

        await using var lateContext = await browser.NewContextAsync();
        var late = await OpenCanvasAsync(lateContext);
        await late.WaitForFunctionAsync(Ink, centre);

        await ResetAsync(viewer);
        await artist.WaitForFunctionAsync(Blank, centre);
        await late.WaitForFunctionAsync(Blank, centre);
    }

    [Fact]
    public async Task AResetByAnyoneClearsAnOutdatedNotice()
    {
        await using var firstContext = await browser.NewContextAsync();
        await using var secondContext = await browser.NewContextAsync();
        var first = await OpenCanvasAsync(firstContext);
        var second = await OpenCanvasAsync(secondContext);

        await ResetAsync(first);
        await ResetButton(first).ClickAsync();
        await Expect(first.Locator(".tools .status")).ToHaveTextAsync("It was just reset. Try again in a second.");

        await ResetAsync(second);
        await Expect(second.Locator(".tools .status")).ToBeEmptyAsync();
        await Expect(first.Locator(".tools .status")).ToBeEmptyAsync();
    }

    [Fact]
    public async Task FinishedStrokesAreKeptInTheBrowser()
    {
        await using var context = await browser.NewContextAsync();
        var artist = await OpenCanvasAsync(context);
        var box = await artist.Locator("canvas.paper").BoundingBoxAsync() ?? throw new InvalidOperationException("The canvas has no size.");
        await artist.Mouse.MoveAsync(box.X + (box.Width * 0.3f), box.Y + (box.Height * 0.6f));
        await artist.Mouse.DownAsync();
        await artist.Mouse.MoveAsync(box.X + (box.Width * 0.7f), box.Y + (box.Height * 0.6f), new() { Steps = 10 });
        await artist.Mouse.UpAsync();

        await EventuallyAsync(async () => await artist.EvaluateAsync<int>(StoredStrokes) == 1);

        await ResetAsync(artist);
        await EventuallyAsync(async () => await artist.EvaluateAsync<int>(StoredStrokes) == 0);
    }

    private const string StoredStrokes = """
        async () => (await indexedDB.databases()).some(d => d.name === 'chaos-canvas') ? await new Promise((resolve, reject) => {
            const request = indexedDB.open('chaos-canvas');
            request.onsuccess = () => {
                const db = request.result;
                if (!db.objectStoreNames.contains('strokes')) { db.close(); resolve(0); return; }
                const count = db.transaction('strokes', 'readonly').objectStore('strokes').count();
                count.onsuccess = () => { db.close(); resolve(count.result); };
                count.onerror = () => { db.close(); reject(count.error); };
            };
            request.onerror = () => reject(request.error);
        }) : 0
        """;

    private static ILocator ResetButton(IPage page) => page.GetByRole(AriaRole.Button, new() { Name = "Reset canvas" });

    private static async Task ResetAsync(IPage page)
    {
        await page.WaitForTimeoutAsync(ResetCooldown);
        await ResetButton(page).ClickAsync();
    }

    private static async Task EventuallyAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 50; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100, TestContext.Current.CancellationToken);
        }

        Assert.True(await condition());
    }

    private static async Task<IPage> OpenCanvasAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync("/canvas");
        await Expect(ResetButton(page)).ToBeEnabledAsync();
        await Expect(page.Locator("canvas.paper[data-ready]")).ToBeVisibleAsync();
        return page;
    }
}
