using System.Collections.Concurrent;
using System.Text;
using PacketFord.RealWeb;

internal sealed class StreamOutput : IDisposable
{
    private readonly BinaryWriter writer;
    private readonly ConcurrentQueue<string> messages = new();
    private readonly AutoResetEvent wake = new(false);
    private readonly Task pump;
    private byte[]? latest;
    private volatile bool closed;

    public StreamOutput(Stream pipe)
    {
        writer = new BinaryWriter(pipe, Encoding.UTF8, leaveOpen: true);
        pump = Task.Run(Run);
    }
    public void Text(string line)
    {
        if (closed) return;
        while (messages.Count >= 64) messages.TryDequeue(out _);
        messages.Enqueue(line); wake.Set();
    }
    public void Frame(byte[] jpeg)
    {
        if (closed) return;
        Interlocked.Exchange(ref latest, jpeg);
        wake.Set();
    }
    public void ClearFrame() => Interlocked.Exchange(ref latest, null);

    private void Run()
    {
        try
        {
            while (!closed)
            {
                while (messages.TryDequeue(out var line)) Wire.Write(writer, Wire.Text, Encoding.UTF8.GetBytes(line));
                var frame = Interlocked.Exchange(ref latest, null);
                if (frame != null) Wire.Write(writer, Wire.Frame, frame);
                else wake.WaitOne(250);
            }
        }
        catch (IOException) { closed = true; }
        catch (ObjectDisposedException) { closed = true; }
    }
    public void Dispose()
    {
        closed = true; wake.Set();
        // Never wait indefinitely for a disconnected client.
        try { if (pump.Wait(1000)) { writer.Dispose(); wake.Dispose(); } } catch { }
    }
}
