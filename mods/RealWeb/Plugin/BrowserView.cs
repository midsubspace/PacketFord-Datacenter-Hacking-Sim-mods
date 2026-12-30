using System;
using System.Globalization;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace PacketFord.RealWeb
{
    internal sealed class BrowserView : IDisposable
    {
        public object Entry, Window, Controller;
        public Texture2D Icon { get; }
        private readonly VisualElement root;
        private readonly Image image;
        private readonly TextField address;
        private readonly Label status;
        private readonly Texture2D texture;
        private readonly ManualLogSource log;
        private BrowserProcess host;
        private float nextFrame, nextMove, restartAfter;
        private bool framePending, editing, failed, wasVisible, pointerDown;
        private int width = 960, height = 540, frameWidth = 960, frameHeight = 540;
        private int grabbedPointer;
        private static readonly Color Dark = new Color(.10f, .13f, .18f);
        private static readonly Color Light = new Color(.88f, .92f, .97f);

        public BrowserView(VisualElement body, ManualLogSource logger)
        {
            root = body; log = logger;
            root.style.backgroundColor = Dark;
            Icon = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++)
            {
                float dx = x - 15.5f, dy = y - 15.5f;
                bool circle = dx * dx + dy * dy < 210;
                bool grid = Math.Abs(dx) < 1.3f || Math.Abs(dy) < 1.3f || Math.Abs(dx) > 9 && Math.Abs(dy) < 8;
                Icon.SetPixel(x, y, circle ? (grid ? Color.white : new Color(.12f,.53f,.86f)) : Color.clear);
            }
            Icon.Apply();
            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row; bar.style.height = 36;
            bar.style.alignItems = Align.Center; root.Add(bar);
            Button Add(string label, Action callback) { var b = new Button(callback) { text = label }; bar.Add(b); return b; }
            Add("‹", () => Send("back")); Add("›", () => Send("forward"));
            Add("↻", () => Send("reload")); Add("Home", () => Navigate("https://www.google.com/"));
            address = new TextField { value = "https://www.google.com/" };
            address.style.flexGrow = 1; bar.Add(address);
            address.RegisterCallback<FocusInEvent>(_ => editing = true);
            address.RegisterCallback<FocusOutEvent>(_ => editing = false);
            address.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Navigate(address.value); image.Focus(); e.StopPropagation(); e.PreventDefault(); }
            });
            Add("Go", () => { Navigate(address.value); image.Focus(); });
            Add("Restart", Restart);
            texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
            image = new Image { image = texture, scaleMode = ScaleMode.StretchToFill, focusable = true, pickingMode = PickingMode.Position };
            image.style.flexGrow = 1; image.style.minHeight = 80; image.style.backgroundColor = Color.white;
            root.Add(image);
            status = new Label("RealWeb • opens a real internet connection when visible.");
            status.style.color = Light; status.style.height = 22; root.Add(status);
            image.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button != 0 && e.button != 1 && e.button != 2) return;
                FocusNative(); image.Focus(); pointerDown = true; grabbedPointer = e.pointerId; image.CapturePointer(e.pointerId);
                SendPoint("down", e.localPosition.x, e.localPosition.y, e.button.ToString());
                e.StopPropagation();
            });
            image.RegisterCallback<PointerUpEvent>(e =>
            {
                SendPoint("up", e.localPosition.x, e.localPosition.y, e.button.ToString());
                pointerDown = false; if (image.HasPointerCapture(e.pointerId)) image.ReleasePointer(e.pointerId);
                e.StopPropagation();
            });
            image.RegisterCallback<PointerCaptureOutEvent>(_ => { if (pointerDown) { pointerDown = false; Send("release"); } });
            image.RegisterCallback<PointerMoveEvent>(e => { if (pointerDown && Time.unscaledTime >= nextMove) { nextMove = Time.unscaledTime + .04f; SendPoint("move", e.localPosition.x, e.localPosition.y); } });
            image.RegisterCallback<WheelEvent>(e =>
            {
                Send("wheel\t" + ((int)(e.delta.x * 35)) + "\t" + ((int)(e.delta.y * 35)));
                e.StopPropagation(); e.PreventDefault();
            });
            image.RegisterCallback<KeyDownEvent>(OnKey);
        }

        internal bool Owns(IEventHandler target)
        {
            var element = target as VisualElement;
            return element != null && (element == root || root.Contains(element));
        }

        private void FocusNative()
        {
            var manager = AccessTools.Field(Controller.GetType(), "windows").GetValue(Controller);
            AccessTools.Method(manager.GetType(), "Focus", new[] { Window.GetType() }).Invoke(manager, new[] { Window });
        }

        private void OnKey(KeyDownEvent e)
        {
            string key = null;
            switch (e.keyCode)
            {
                case KeyCode.Return: case KeyCode.KeypadEnter: key = "Enter"; break;
                case KeyCode.Backspace: key = "Backspace"; break;
                case KeyCode.Delete: key = "Delete"; break;
                case KeyCode.Tab: key = "Tab"; break;
                case KeyCode.Escape: key = "Escape"; break;
                case KeyCode.LeftArrow: key = "ArrowLeft"; break;
                case KeyCode.RightArrow: key = "ArrowRight"; break;
                case KeyCode.UpArrow: key = "ArrowUp"; break;
                case KeyCode.DownArrow: key = "ArrowDown"; break;
                case KeyCode.Home: key = "Home"; break;
                case KeyCode.End: key = "End"; break;
                case KeyCode.PageUp: key = "PageUp"; break;
                case KeyCode.PageDown: key = "PageDown"; break;
            }
            if (e.ctrlKey || e.commandKey)
            {
                if ((int)e.keyCode >= (int)KeyCode.A && (int)e.keyCode <= (int)KeyCode.Z) key = "Control+" + e.keyCode.ToString().ToLowerInvariant();
            }
            else if (key != null && e.shiftKey) key = "Shift+" + key;
            if (key != null) Send("key\t" + key);
            else if (!char.IsControl(e.character) && e.character != '\0' && !e.ctrlKey && !e.altKey && !e.commandKey)
                Send("text\t" + BrowserProcess.Encode(e.character.ToString()));
            e.StopImmediatePropagation(); e.PreventDefault();
        }

        private void SendPoint(string op, float x, float y, string extra = "")
        {
            var px = Mathf.Clamp((int)(x / Mathf.Max(1, image.resolvedStyle.width) * frameWidth), 0, frameWidth - 1);
            var py = Mathf.Clamp((int)(y / Mathf.Max(1, image.resolvedStyle.height) * frameHeight), 0, frameHeight - 1);
            Send(op + "\t" + px + "\t" + py + (extra.Length > 0 ? "\t" + extra : ""));
        }

        private void Navigate(string text)
        {
            text = text.Trim();
            if (text.Length == 0) return;
            if (!text.Contains(" ") && !text.Contains("://") && text.Contains(".")) text = "https://" + text;
            else if (!text.Contains("://")) text = "https://www.google.com/search?q=" + Uri.EscapeDataString(text);
            if (!Uri.TryCreate(text, UriKind.Absolute, out var uri) || (uri.Scheme != "https" && uri.Scheme != "http"))
            { status.text = "Only HTTP and HTTPS addresses are supported."; return; }
            Send("nav\t" + BrowserProcess.Encode(uri.AbsoluteUri));
        }

        private void Send(string command) { if (host != null && !host.Send(command)) status.text = "Browser busy or disconnected."; }

        private void Restart()
        {
            host?.Dispose(); host = null; framePending = false; failed = false; restartAfter = Time.unscaledTime + 7f;
            status.text = "Restarting browser…";
        }

        public void Tick()
        {
            try
            {
                if (Window == null || Controller == null) return;
                var visible = (bool)AccessTools.Property(Window.GetType(), "IsVisible").GetValue(Window, null)
                    && (bool)AccessTools.Property(Controller.GetType(), "IsDesktopVisible").GetValue(Controller, null);
                if (!visible && wasVisible && pointerDown) { Send("release"); pointerDown = false; if (image.HasPointerCapture(grabbedPointer)) image.ReleasePointer(grabbedPointer); }
                wasVisible = visible;
                if (visible && host == null && !failed && Time.unscaledTime >= restartAfter)
                {
                    try { host = new BrowserProcess(log); status.text = "Starting Chromium…"; }
                    catch (Exception e) { failed = true; status.text = "Browser startup failed: " + e.Message; log.LogError(e); }
                }
                if (host == null) return;
                while (host.TryRead(out var line))
                {
                    var part = line.Split('\t');
                    if (part[0] == "frame" && part.Length == 5)
                    {
                        framePending = false;
                        if (texture.LoadImage(Convert.FromBase64String(part[4])))
                        {
                            frameWidth = texture.width; frameHeight = texture.height; image.MarkDirtyRepaint();
                        }
                        if (!editing) address.SetValueWithoutNotify(BrowserProcess.Decode(part[1]));
                        status.text = BrowserProcess.Decode(part[2]);
                    }
                    else if (part[0] == "error") { framePending = false; status.text = BrowserProcess.Decode(part[1]); }
                    else if (part[0] == "ready") { status.text = "Chromium ready"; }
                }
                if (!host.Alive) { status.text = "Browser disconnected. Use Restart."; failed = true; host.Dispose(); host = null; framePending = false; return; }
                if (!visible || framePending || Time.unscaledTime < nextFrame) return;
                width = Mathf.Clamp(Mathf.RoundToInt(image.resolvedStyle.width), 320, 1600);
                height = Mathf.Clamp(Mathf.RoundToInt(image.resolvedStyle.height), 200, 1000);
                nextFrame = Time.unscaledTime + .16f;
                framePending = host.Send("frame\t" + width + "\t" + height);
            }
            catch (Exception e)
            {
                status.text = "RealWeb error: " + e.Message;
                log.LogWarning(e); failed = true; host?.Dispose(); host = null; framePending = false;
            }
        }

        public void Dispose()
        {
            host?.Dispose(); host = null;
            UnityEngine.Object.Destroy(texture);
            UnityEngine.Object.Destroy(Icon);
        }
    }
}
