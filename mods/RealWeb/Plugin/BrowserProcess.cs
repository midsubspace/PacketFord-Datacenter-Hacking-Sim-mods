using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using BepInEx;
using BepInEx.Logging;

namespace PacketFord.RealWeb
{
    internal sealed class BrowserProcess : IDisposable
    {
        private readonly Process process;
        private readonly object commandLock = new object();
        private readonly LinkedList<string> outgoing = new LinkedList<string>();
        private readonly AutoResetEvent wake = new AutoResetEvent(false);
        private readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
        private readonly Thread writer, reader;
        private byte[] latest;
        private volatile bool disposed, readerFailed;
        internal bool Alive { get { try { return !disposed && !readerFailed && !process.HasExited; } catch { return false; } } }
        internal static string Encode(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        internal static string Decode(string value) => Encoding.UTF8.GetString(Convert.FromBase64String(value));

        public BrowserProcess(ManualLogSource log)
        {
            var folder = Path.Combine(Paths.BepInExRootPath, "RealWebHost");
            var exe = Path.Combine(folder, "RealWebHost.exe");
            if (!File.Exists(exe)) throw new FileNotFoundException("RealWebHost.exe missing. Re-extract the full mod ZIP.");
            var profile = Path.Combine(Paths.ConfigPath, "RealWebProfile");
            Directory.CreateDirectory(profile);
            var start = new ProcessStartInfo(exe, "\"" + profile + "\"")
            {
                WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true
            };
            start.EnvironmentVariables["PLAYWRIGHT_BROWSERS_PATH"] = Path.Combine(folder, "browsers");
            process = new Process { StartInfo = start };
            process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) log.LogWarning("RealWeb host: " + e.Data); };
            if (!process.Start()) throw new InvalidOperationException("Could not start browser helper.");
            process.BeginErrorReadLine();
            writer = new Thread(() =>
            {
                try
                {
                    while (!disposed)
                    {
                        string line = null;
                        lock (commandLock)
                        {
                            if (outgoing.First != null) { line = outgoing.First.Value; outgoing.RemoveFirst(); }
                        }
                        if (line == null) { wake.WaitOne(250); continue; }
                        process.StandardInput.WriteLine(line); process.StandardInput.Flush();
                    }
                }
                catch (Exception) { readerFailed = true; }
                finally { try { process.StandardInput.Close(); } catch { } }
            }) { IsBackground = true };
            reader = new Thread(() =>
            {
                try
                {
                    using (var binary = new BinaryReader(process.StandardOutput.BaseStream))
                    {
                        while (Wire.Read(binary, out var kind, out var payload))
                        {
                            if (kind == Wire.Frame) Interlocked.Exchange(ref latest, payload);
                            else
                            {
                                while (incoming.Count >= 64) incoming.TryDequeue(out _);
                                incoming.Enqueue(Encoding.UTF8.GetString(payload));
                            }
                        }
                    }
                }
                catch (Exception e) { if (!disposed) log.LogWarning("RealWeb stream: " + e.Message); }
                finally { readerFailed = true; }
            }) { IsBackground = true };
            writer.Start(); reader.Start();
        }

        internal bool Send(string line)
        {
            if (!Alive) return false;
            lock (commandLock)
            {
                if (disposed) return false;
                bool move = line.StartsWith("move\t", StringComparison.Ordinal);
                // Keep the newest consecutive hover/drag sample, not a replay of old movement.
                if (move && outgoing.Last != null && outgoing.Last.Value.StartsWith("move\t", StringComparison.Ordinal))
                    outgoing.Last.Value = line;
                else
                {
                    if (outgoing.Count >= 128)
                    {
                        if (move) return true;
                        var node = outgoing.First;
                        while (node != null && !node.Value.StartsWith("move\t", StringComparison.Ordinal)) node = node.Next;
                        if (node == null) return false;
                        outgoing.Remove(node);
                    }
                    outgoing.AddLast(line);
                }
                wake.Set();
            }
            return true;
        }
        internal bool TryRead(out string line) => incoming.TryDequeue(out line);
        internal byte[] TakeFrame() => Interlocked.Exchange(ref latest, null);
        internal void ClearFrame() => Interlocked.Exchange(ref latest, null);
        public void Dispose()
        {
            if (disposed) return;
            disposed = true; wake.Set();
            var p = process;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { if (!p.WaitForExit(6000)) p.Kill(); }
                catch { }
                finally { p.Dispose(); if (writer.Join(1000)) wake.Dispose(); }
            });
        }
    }
}
