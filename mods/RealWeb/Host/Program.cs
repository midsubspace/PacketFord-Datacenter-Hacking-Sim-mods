using Microsoft.Playwright;
using System.Text;

static string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
static int Num(string value) => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
static MouseButton Button(string value) => value switch { "1" => MouseButton.Right, "2" => MouseButton.Middle, _ => MouseButton.Left };
static void Write(string value) { Console.WriteLine(value); Console.Out.Flush(); }

if (args.Length != 1) { Console.Error.WriteLine("Expected profile directory or --smoke"); return 2; }
var smoke = args[0] == "--smoke";
var profile = smoke ? Path.Combine(Path.GetTempPath(), "RealWebSmoke-" + Guid.NewGuid()) : Path.GetFullPath(args[0]);
Directory.CreateDirectory(profile);
try
{
    using var playwright = await Playwright.CreateAsync();
    await using var context = await playwright.Chromium.LaunchPersistentContextAsync(profile, new()
    {
        Headless = true, ChromiumSandbox = true, AcceptDownloads = false,
        ViewportSize = new() { Width = 960, Height = 540 },
        IgnoreHTTPSErrors = false
    });
    var page = context.Pages.FirstOrDefault() ?? await context.NewPageAsync();
    page.SetDefaultTimeout(8000);
    page.SetDefaultNavigationTimeout(15000);
    page.Dialog += async (_, dialog) => { try { await dialog.DismissAsync(); } catch { } };
    page.Download += async (_, download) => { try { await download.CancelAsync(); } catch { } };
    page.Popup += async (_, popup) => { try { await popup.CloseAsync(); } catch { } };
    if (smoke)
    {
        await page.RouteAsync("https://realweb.test/**", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = "<html><body><input id='test'><button onclick=\"document.title=document.getElementById('test').value\">Go</button></body></html>"
        }));
        await page.GotoAsync("https://realweb.test/");
        await page.Locator("#test").FillAsync("RealWeb");
        await page.GetByRole(AriaRole.Button).ClickAsync();
        if (await page.TitleAsync() != "RealWeb") throw new Exception("Browser input smoke test failed.");
        var screenshot = await page.ScreenshotAsync(new() { Type = ScreenshotType.Jpeg });
        if (screenshot.Length < 100 || screenshot[0] != 0xff || screenshot[1] != 0xd8) throw new Exception("JPEG smoke test failed.");
        Console.WriteLine("Chromium navigation, input and JPEG capture passed.");
        return 0;
    }

    // Block unsupported top-level navigation schemes; the helper accepts no code or file paths from the page.
    await context.RouteAsync("**/*", async route =>
    {
        if (route.Request.IsNavigationRequest && Uri.TryCreate(route.Request.Url, UriKind.Absolute, out var url)
            && url.Scheme != "https" && url.Scheme != "http")
            await route.AbortAsync();
        else await route.ContinueAsync();
    });
    Write("ready");
    try { await page.GotoAsync("https://www.google.com/", new() { WaitUntil = WaitUntilState.DOMContentLoaded }); }
    catch (Exception ex) { Write("error\t" + B64(ex.Message)); }

    int width = 960, height = 540;
    var held = new HashSet<MouseButton>();
    string? line;
    while ((line = await Console.In.ReadLineAsync()) != null)
    {
        var p = line.Split('\t');
        try
        {
            switch (p[0])
            {
                case "nav":
                    if (!Uri.TryCreate(Decode(p[1]), UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
                        throw new InvalidOperationException("Only HTTP and HTTPS navigation supported");
                    await page.GotoAsync(uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded }); break;
                case "back": await page.GoBackAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded }); break;
                case "forward": await page.GoForwardAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded }); break;
                case "reload": await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded }); break;
                case "down":
                    await page.Mouse.MoveAsync(Num(p[1]), Num(p[2]));
                    var down = Button(p[3]);
                    if (held.Add(down)) await page.Mouse.DownAsync(new() { Button = down }); break;
                case "up":
                    await page.Mouse.MoveAsync(Num(p[1]), Num(p[2]));
                    var up = Button(p[3]);
                    if (held.Remove(up)) await page.Mouse.UpAsync(new() { Button = up }); break;
                case "release":
                    foreach (var button in held) await page.Mouse.UpAsync(new() { Button = button });
                    held.Clear(); break;
                case "move": await page.Mouse.MoveAsync(Num(p[1]), Num(p[2])); break;
                case "wheel": await page.Mouse.WheelAsync(Num(p[1]), Num(p[2])); break;
                case "text": await page.Keyboard.InsertTextAsync(Decode(p[1])); break;
                case "key": await page.Keyboard.PressAsync(p[1]); break;
                case "frame":
                    var w = Math.Clamp(Num(p[1]), 320, 1600); var h = Math.Clamp(Num(p[2]), 200, 1000);
                    if (width != w || height != h) { width = w; height = h; await page.SetViewportSizeAsync(width, height); }
                    var jpeg = await page.ScreenshotAsync(new() { Type = ScreenshotType.Jpeg, Quality = 75, Timeout = 8000 });
                    Write("frame\t" + B64(page.Url) + "\t" + B64(await page.TitleAsync()) + "\t" + width + "x" + height + "\t" + Convert.ToBase64String(jpeg)); break;
                case "quit": return 0;
            }
        }
        catch (Exception ex) { Write("error\t" + B64(ex.Message)); }
    }
    return 0;
}
catch (Exception ex) { Write("error\t" + B64(ex.Message)); Console.Error.WriteLine(ex); return 1; }
finally { if (smoke) try { Directory.Delete(profile, true); } catch { } }
