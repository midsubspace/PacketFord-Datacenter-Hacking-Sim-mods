using Microsoft.Playwright;
using System.Text;
using System.Diagnostics;
using System.Collections.Concurrent;
using PacketFord.RealWeb;

static string B64(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));
static int Num(string value) => int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
static MouseButton Button(string value) => value switch { "1" => MouseButton.Right, "2" => MouseButton.Middle, _ => MouseButton.Left };

if (args.Length != 1) { Console.Error.WriteLine("Expected profile directory or --smoke"); return 2; }
var smoke = args[0] == "--smoke";
using var output = smoke ? null : new StreamOutput(Console.OpenStandardOutput());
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
    var session = await context.NewCDPSessionAsync(page);
    if (smoke)
    {
        var frames = new ConcurrentQueue<byte[]>();
        await using var testStream = new Screencast(session, f => { if (frames.Count < 30) frames.Enqueue(f); });
        await page.RouteAsync("https://realweb.test/**", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = "<html><style>@keyframes pulse{from{background:red}to{background:blue}}body{animation:pulse .5s infinite alternate}</style><body><input id='test'><button onclick=\"document.title=document.getElementById('test').value\">Go</button></body></html>"
        }));
        await page.GotoAsync("https://realweb.test/");
        await testStream.StartAsync(960, 540, 30, 60);
        await page.Locator("#test").FillAsync("RealWeb");
        await page.GetByRole(AriaRole.Button).ClickAsync();
        if (await page.TitleAsync() != "RealWeb") throw new Exception("Browser input smoke test failed.");
        async Task WaitFrames(int count)
        {
            var timer = Stopwatch.StartNew();
            while (frames.Count < count && timer.Elapsed < TimeSpan.FromSeconds(10)) await Task.Delay(50);
            if (frames.Count < count) throw new Exception("Chromium did not produce enough screencast frames.");
        }
        await WaitFrames(3);
        if (!frames.TryDequeue(out var jpeg) || jpeg.Length < 100 || jpeg[0] != 0xff || jpeg[1] != 0xd8)
            throw new Exception("Screencast JPEG invalid.");
        using (var buffer = new MemoryStream())
        {
            using var binary = new BinaryWriter(buffer, Encoding.UTF8, true);
            Wire.Write(binary, Wire.Text, Encoding.UTF8.GetBytes("ready\t2"));
            Wire.Write(binary, Wire.Frame, jpeg);
            buffer.Position = 0;
            using var reader = new BinaryReader(buffer);
            if (!Wire.Read(reader, out var k1, out var a) || k1 != Wire.Text || Encoding.UTF8.GetString(a) != "ready\t2" ||
                !Wire.Read(reader, out var k2, out var b) || k2 != Wire.Frame || !jpeg.SequenceEqual(b))
                throw new Exception("Binary protocol roundtrip failed.");
        }
        await testStream.StopAsync();
        await Task.Delay(250);
        frames.Clear();
        await Task.Delay(350);
        if (!frames.IsEmpty) throw new Exception("Frames arrived after stop.");
        await page.SetViewportSizeAsync(640, 400);
        await testStream.StartAsync(640, 400, 15, 50);
        await WaitFrames(3);
        await testStream.StopAsync();
        Console.WriteLine("Chromium navigation/input, continuous screencast, binary frame protocol, pause and resized resume passed.");
        return 0;
    }

    await using var cast = new Screencast(session, output!.Frame);
    // Preserve Build 1 navigation safety policy.
    await context.RouteAsync("**/*", async route =>
    {
        if (route.Request.IsNavigationRequest && Uri.TryCreate(route.Request.Url, UriKind.Absolute, out var url)
            && url.Scheme != "https" && url.Scheme != "http")
            await route.AbortAsync();
        else await route.ContinueAsync();
    });

    void Location() => output.Text("location\t" + B64(page.Url));
    page.FrameNavigated += (_, frame) => { if (frame == page.MainFrame) Location(); };
    page.DOMContentLoaded += async (_, _) =>
    {
        try { output.Text("title\t" + B64(await page.TitleAsync())); } catch { }
    };
    output.Text("ready\t2");
    try { await page.GotoAsync("https://www.google.com/", new() { WaitUntil = WaitUntilState.Commit }); }
    catch (Exception ex) { output.Text("error\t" + B64(ex.Message)); }

    int width = 960, height = 540;
    float X(string x) => Math.Clamp(Num(x) / 10000f * width, 0, width - 1);
    float Y(string y) => Math.Clamp(Num(y) / 10000f * height, 0, height - 1);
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
                    await page.GotoAsync(uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.Commit }); Location(); break;
                case "back": await page.GoBackAsync(new() { WaitUntil = WaitUntilState.Commit }); Location(); break;
                case "forward": await page.GoForwardAsync(new() { WaitUntil = WaitUntilState.Commit }); Location(); break;
                case "reload": await page.ReloadAsync(new() { WaitUntil = WaitUntilState.Commit }); Location(); break;
                case "down":
                    await page.Mouse.MoveAsync(X(p[1]), Y(p[2]));
                    var down = Button(p[3]);
                    if (held.Add(down)) await page.Mouse.DownAsync(new() { Button = down }); break;
                case "up":
                    await page.Mouse.MoveAsync(X(p[1]), Y(p[2]));
                    var up = Button(p[3]);
                    if (held.Remove(up)) await page.Mouse.UpAsync(new() { Button = up }); break;
                case "release":
                    foreach (var button in held) await page.Mouse.UpAsync(new() { Button = button });
                    held.Clear(); break;
                case "move": await page.Mouse.MoveAsync(X(p[1]), Y(p[2])); break;
                case "wheel":
                    await page.Mouse.MoveAsync(X(p[1]), Y(p[2]));
                    await page.Mouse.WheelAsync(Num(p[3]), Num(p[4])); break;
                case "text": await page.Keyboard.InsertTextAsync(Decode(p[1])); break;
                case "key": await page.Keyboard.PressAsync(p[1]); break;
                case "stream":
                    await cast.StopAsync(); output.ClearFrame();
                    width = Math.Clamp(Num(p[1]), 320, 1600);
                    height = Math.Clamp(Num(p[2]), 200, 1000);
                    await page.SetViewportSizeAsync(width, height);
                    await cast.StartAsync(width, height, Num(p[3]), Num(p[4]));
                    Location(); output.Text("streaming"); break;
                case "pause":
                    await cast.StopAsync(); output.ClearFrame(); output.Text("paused"); break;
                case "quit": return 0;
            }
        }
        catch (Exception ex) { output.Text("error\t" + B64(ex.Message)); }
    }
    return 0;
}
catch (Exception ex) { output?.Text("error\t" + B64(ex.Message)); Console.Error.WriteLine(ex); return 1; }
finally { if (smoke) try { Directory.Delete(profile, true); } catch { } }
