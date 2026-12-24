using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Playwright;

namespace MusicService.Core.Infrastructure.Network;

public static class WebDownloader
{
    public static async Task<string?> DownloadFileByButtonClassAsync(
        string targetFolder,
        string buttonHtmlClass,
        string pageUrl)
    {
        Environment.SetEnvironmentVariable(
            "PLAYWRIGHT_DRIVER_SEARCH_PATH",
            AppContext.BaseDirectory
        );
        
        using IPlaywright playwright = await Playwright.CreateAsync();
        await using IBrowser? browser = await TryLaunchEdgeOrChromeAsync(playwright, headless: true);

        if (browser is null)
        {
            return null;
        }

        await using IBrowserContext context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            AcceptDownloads = true
        });

        IPage page = await context.NewPageAsync();

        await page.RouteAsync("**/*", async route =>
        {
            string type = route.Request.ResourceType;
            
            if (type is "image" or "stylesheet" or "font" or "media")
            {
                await route.AbortAsync();
            }
            else
            {
                await route.ContinueAsync();
            }
        });

        await page.GotoAsync(pageUrl, new PageGotoOptions
        {
            WaitUntil = WaitUntilState.DOMContentLoaded
        });

        string selector = "." + string.Join(".", buttonHtmlClass.Trim().TrimStart('.').Split(' ', StringSplitOptions.RemoveEmptyEntries));
        ILocator button = page.Locator(selector).First;

        await button.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Visible,
            Timeout = 15000
        });

        IDownload download = await page.RunAndWaitForDownloadAsync(async () =>
        {
            await button.ClickAsync();
        });

        string destinationPath = Path.Combine(targetFolder, download.SuggestedFilename);
        await download.SaveAsAsync(destinationPath);

        return destinationPath;
    }


    private static async Task<IBrowser?> TryLaunchEdgeOrChromeAsync(IPlaywright playwright, bool headless)
    {
        string[] channels = { "msedge", "chrome" };

        foreach (string channel in channels)
        {
            try
            {
                return await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
                {
                    Channel = channel,
                    Headless = headless,
                    Args = new[]
                    {
                        "--disable-gpu",
                        "--disable-extensions",
                        "--disable-dev-shm-usage",
                        "--no-first-run",
                        "--no-default-browser-check"
                    }
                });
            }
            catch
            {
            }
        }

        return null;
    }
}
