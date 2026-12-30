using System.Diagnostics;
using Microsoft.Playwright;

internal sealed class Screencast : IAsyncDisposable
{
    private readonly ICDPSession session;
    private readonly Action<byte[]> publish;
    private long lastFrame;
    private volatile int fps = 30;
    private volatile bool active;

    public Screencast(ICDPSession session, Action<byte[]> publish)
    {
        this.session = session; this.publish = publish;
        session.Event("Page.screencastFrame").OnEvent += (sender, data) =>
        {
            if (!data.HasValue) return;
            var value = data.Value;
            if (!value.TryGetProperty("sessionId", out var id)) return;
            // ACK every event, even when throttled or hidden. Never block CDP on pipe I/O.
            _ = AckAsync(id.GetInt32());
            if (!active) return;
            long now = Stopwatch.GetTimestamp();
            long previous = Interlocked.Read(ref lastFrame);
            if (now - previous < Stopwatch.Frequency * 9 / (fps * 10)) return;
            if (Interlocked.CompareExchange(ref lastFrame, now, previous) != previous) return;
            try
            {
                var encoded = value.GetProperty("data").GetString();
                if (!string.IsNullOrEmpty(encoded) && active) publish(Convert.FromBase64String(encoded));
            }
            catch (Exception ex) { Console.Error.WriteLine("Frame decode: " + ex.Message); }
        };
    }

    private async Task AckAsync(int id)
    {
        try { await session.SendAsync("Page.screencastFrameAck", new Dictionary<string, object> { ["sessionId"] = id }); }
        catch { /* session may have closed */ }
    }

    public async Task StartAsync(int width, int height, int cap, int quality)
    {
        await StopAsync();
        fps = Math.Clamp(cap, 10, 60);
        Interlocked.Exchange(ref lastFrame, 0);
        active = true;
        try
        {
            await session.SendAsync("Page.startScreencast", new Dictionary<string, object>
            {
                ["format"] = "jpeg", ["quality"] = Math.Clamp(quality, 35, 90),
                ["maxWidth"] = width, ["maxHeight"] = height,
                ["everyNthFrame"] = Math.Max(1, 60 / fps / 2)
            });
        }
        catch { active = false; throw; }
    }
    public async Task StopAsync()
    {
        if (!active) return;
        active = false;
        await session.SendAsync("Page.stopScreencast");
    }
    public async ValueTask DisposeAsync()
    {
        try { await StopAsync(); } catch { }
        try { await session.DetachAsync(); } catch { }
    }
}
