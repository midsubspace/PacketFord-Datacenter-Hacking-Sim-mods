using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UIElements;

namespace PacketFord.RealWeb
{
    [BepInPlugin("com.midsubspace.packetford.realweb", "PacketFord RealWeb", "0.1.1")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        internal const string Id = "midsubspace-realweb";
        private Harmony harmony;
        private readonly Dictionary<object, BrowserView> views = new Dictionary<object, BrowserView>();
        private static Type controller;
        private static MethodInfo register, openApp;
        private static FieldInfo desktop, icons;

        private void Awake()
        {
            Instance = this;
            try
            {
                controller = AccessTools.TypeByName("TheHacking.UI.HexOSController")
                    ?? throw new InvalidOperationException("HexOSController not found");
                register = RequireMethod(controller, "Register", typeof(string), typeof(string), typeof(Texture2D), typeof(string), typeof(Rect), typeof(bool));
                openApp = AccessTools.Method(controller, "OpenApp", new[] { register.ReturnType }) ?? throw new MissingMethodException("OpenApp");
                desktop = AccessTools.Field(controller, "desktop") ?? throw new MissingFieldException("desktop");
                icons = AccessTools.Field(controller, "icons") ?? throw new MissingFieldException("icons");
                RequireMethod(icons.FieldType, "Add", typeof(string), typeof(string), typeof(Texture2D), typeof(Action));
                harmony = new Harmony("com.midsubspace.packetford.realweb");
                harmony.Patch(RequireMethod(controller, "RegisterApps"), postfix: new HarmonyMethod(typeof(Plugin), nameof(RegisterPostfix)));
                harmony.Patch(RequireMethod(controller, "Start"), postfix: new HarmonyMethod(typeof(Plugin), nameof(StartPostfix)));
                harmony.Patch(RequireMethod(controller, "OnAnyKeyDown", typeof(KeyDownEvent)), prefix: new HarmonyMethod(typeof(Plugin), nameof(KeyPrefix)));
                harmony.Patch(RequireMethod(controller, "OnDestroy"), prefix: new HarmonyMethod(typeof(Plugin), nameof(DestroyPrefix)));
                Logger.LogInfo("RealWeb 0.1.1 Build 2 Experimental: native HexOS hooks installed.");
            }
            catch (Exception e)
            {
                harmony?.UnpatchSelf();
                Logger.LogError("RealWeb disabled: " + e);
            }
        }

        private static MethodInfo RequireMethod(Type t, string name, params Type[] args) =>
            AccessTools.Method(t, name, args) ?? throw new MissingMethodException(t.FullName, name);

        private static void RegisterPostfix(object __instance)
        {
            VisualElement body = null;
            BrowserView view = null;
            try
            {
                if (Instance.views.ContainsKey(__instance)) return;
                var root = (VisualElement)desktop.GetValue(__instance);
                var parent = root.Q<VisualElement>("apps") ?? throw new InvalidOperationException("HexOS apps container missing");
                body = new VisualElement { name = "content-midsubspace-realweb" };
                body.style.flexGrow = 1;
                parent.Add(body);
                view = new BrowserView(body, Instance.Logger);
                var entry = register.Invoke(__instance, new object[] { Id, "RealWeb", view.Icon, body.name, new Rect(100, 65, 920, 650), true });
                // Register derives the display name from a localization key which this mod does not own.
                AccessTools.Field(entry.GetType(), "Name").SetValue(entry, "RealWeb");
                AccessTools.Field(entry.GetType(), "Keywords").SetValue(entry, "internet browser web realweb");
                AccessTools.Field(entry.GetType(), "InStartMenu").SetValue(entry, true);
                view.Entry = entry;
                view.Window = AccessTools.Field(entry.GetType(), "Window").GetValue(entry);
                view.Controller = __instance;
                Instance.views.Add(__instance, view);
                Instance.Logger.LogInfo("Registered RealWeb native app before taskbar construction.");
            }
            catch (Exception e)
            {
                // Do not let a mod exception propagate into HexOS initialization.
                view?.Dispose();
                body?.RemoveFromHierarchy();
                Instance.Logger.LogError("RealWeb registration failed: " + e);
            }
        }

        private static void StartPostfix(object __instance)
        {
            if (!Instance.views.TryGetValue(__instance, out var view)) return;
            try
            {
                var desktopIcons = icons.GetValue(__instance);
                RequireMethod(desktopIcons.GetType(), "Add", typeof(string), typeof(string), typeof(Texture2D), typeof(Action))
                    .Invoke(desktopIcons, new object[] { Id, "RealWeb", view.Icon, (Action)(() => openApp.Invoke(__instance, new[] { view.Entry })) });
                RequireMethod(desktopIcons.GetType(), "LoadLayout").Invoke(desktopIcons, null);
                RequireMethod(desktopIcons.GetType(), "Refresh").Invoke(desktopIcons, null);
                Instance.Logger.LogInfo("Added RealWeb desktop icon.");
            }
            catch (Exception e) { Instance.Logger.LogWarning("Desktop icon unavailable; taskbar/start menu may still work: " + e); }
        }

        private static bool KeyPrefix(object __instance, KeyDownEvent __0)
        {
            // HexOS forwards ordinary key events into game-side logic. Suppress only events originating in RealWeb.
            return Instance == null || !Instance.views.TryGetValue(__instance, out var view) || !view.Owns(__0.target);
        }

        private static void DestroyPrefix(object __instance)
        {
            if (Instance == null || !Instance.views.TryGetValue(__instance, out var view)) return;
            view.Dispose();
            Instance.views.Remove(__instance);
        }

        private void Update()
        {
            foreach (var view in views.Values) view.Tick();
        }

        private void OnDestroy()
        {
            foreach (var view in views.Values) view.Dispose();
            views.Clear();
            harmony?.UnpatchSelf();
        }
    }
}
