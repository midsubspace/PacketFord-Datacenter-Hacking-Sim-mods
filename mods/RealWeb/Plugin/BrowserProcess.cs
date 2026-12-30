using System;
using System.Collections.Concurrent;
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
        private readonly BlockingCollection<string> outgoing = new BlockingCollection<string>(128);
        private readonly ConcurrentQueue<string> incoming = new ConcurrentQueue<string>();
        private readonly Thread writer, reader;
        private bool disposed;
        internal bool Alive { get { try { return !disposed && !process.HasExited; } catch { return false; } } }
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
                try { foreach (var line in outgoing.GetConsumingEnumerable()) { process.StandardInput.WriteLine(line); process.StandardInput.Flush(); } }
                catch (Exception) { }
                finally { try { process.StandardInput.Close(); } catch { } }
            }) { IsBackground = true };
            reader = new Thread(() =>
            {
                try { string line; while ((line = process.StandardOutput.ReadLine()) != null) incoming.Enqueue(line); }
                catch (Exception) { }
            }) { IsBackground = true };
            writer.Start(); reader.Start();
        }

        internal bool Send(string line) { try { return Alive && outgoing.TryAdd(line); } catch { return false; } }
        internal bool TryRead(out string line) => incoming.TryDequeue(out line);
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            // Let the subprocess flush its profile; never block Unity's main thread.
            outgoing.CompleteAdding();
            var p = process;
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try { if (!p.WaitForExit(6000)) p.Kill(); }
                catch { }
                finally { p.Dispose(); }
            });
        }
    }
}
