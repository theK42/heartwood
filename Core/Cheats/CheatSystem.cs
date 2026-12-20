using System;
using System.Collections.Generic;
using Heartwood.UI;
using UnityEngine;

namespace Heartwood.Cheats
{
    // The cheats a game has registered. Everything here but Open and Custom cheats' own screens
    // works without any menu on screen.
    public static class CheatSystem
    {
        private static readonly List<Action<CheatMenu>> _builders = new();
        private static readonly List<Func<string>> _info = new();
        private static CheatMenuModal _menu;

        // For statics that outlive Play mode when domain reload is off. Runs before the game's
        // BeforeSplashScreen registrations.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Clear();
            _menu = null;
        }

        // Forgets every registered cheat and info line.
        public static void Clear()
        {
            _builders.Clear();
            _info.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
        private static void Install() => CheatAccess.Opener = Open;

        public static void Add(Action<CheatMenu> build) =>
            _builders.Add(build ?? throw new ArgumentNullException(nameof(build)));

        // A line for the text area at the bottom of the menu: player id, server, and so on.
        public static void AddInfo(Func<string> line) =>
            _info.Add(line ?? throw new ArgumentNullException(nameof(line)));

        // The tree as it is right now. The root is an unnamed category.
        public static CheatNode Build()
        {
            var root = new CheatNode { Kind = CheatKind.Category, Name = "", Path = "", Label = "Cheats" };
            var menu = new CheatMenu(root);
            foreach (var build in _builders)
            {
                // One broken builder shouldn't take the others' cheats with it.
                try { build(menu); }
                catch (Exception e) { Debug.LogException(e); }
            }
            return root;
        }

        public static string Info()
        {
            var lines = new List<string>();
            foreach (var line in _info)
            {
                try
                {
                    var text = line();
                    if (!string.IsNullOrEmpty(text)) lines.Add(text);
                }
                catch (Exception e) { Debug.LogException(e); }
            }
            return string.Join("\n", lines);
        }

        // Null when there is no such cheat in the current context. "" is the root.
        public static CheatNode Find(string path)
        {
            var node = Build();
            if (string.IsNullOrEmpty(path)) return node;
            foreach (var name in path.Split('/'))
            {
                node = node.ChildList.Find(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));
                if (node == null) return null;
            }
            return node;
        }

        // Every entry below the root, categories included, in menu order.
        public static IEnumerable<CheatNode> All(CheatNode from = null)
        {
            foreach (var child in (from ?? Build()).Children)
            {
                yield return child;
                foreach (var below in All(child)) yield return below;
            }
        }

        public static IEnumerable<CheatNode> Search(string query)
        {
            foreach (var node in All())
                if (node.Label.IndexOf(query ?? "", StringComparison.OrdinalIgnoreCase) >= 0)
                    yield return node;
        }

        // Runs a cheat without its UI. `value` is the option for a choice, on/off for a toggle
        // (flips it when omitted), and the space-separated arguments of a custom cheat. Throws
        // if the cheat can't be run; an open menu closes or refreshes as if it had been pressed.
        public static void Run(string path, string value = null)
        {
            var node = Find(path) ?? throw new ArgumentException($"No cheat '{path}' right now.");
            switch (node.Kind)
            {
                case CheatKind.Action:
                    node.Press();
                    break;

                case CheatKind.Toggle:
                    node.Set(string.IsNullOrEmpty(value) ? node.On != true : ParseSwitch(value));
                    break;

                case CheatKind.Choice:
                    var index = IndexOfOption(node, value);
                    if (index < 0)
                        throw new ArgumentException(
                            $"'{path}' takes one of: {string.Join(", ", node.Options)}.");
                    node.Pick(index);
                    break;

                case CheatKind.Custom:
                    if (node.Run == null)
                        throw new InvalidOperationException($"'{path}' can only be used from the menu.");
                    node.Run((value ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries));
                    break;

                default:
                    throw new ArgumentException($"'{path}' is a category.");
            }
            Finished(node.KeepOpen);
        }

        private static int IndexOfOption(CheatNode node, string value)
        {
            for (var i = 0; i < node.Options.Count; i++)
                if (string.Equals(node.Options[i], value, StringComparison.OrdinalIgnoreCase))
                    return i;
            return -1;
        }

        private static bool ParseSwitch(string value) => value.ToLowerInvariant() switch
        {
            "on" or "true" or "1" => true,
            "off" or "false" or "0" => false,
            _ => throw new ArgumentException($"A toggle takes on or off, not '{value}'."),
        };

        // ---- The menu ----

        public static bool IsOpen => _menu != null;

        // What the open menu is showing, for agents and tests. Null when it isn't open.
        public static CheatMenuState State
        {
            get
            {
                if (_menu == null) return null;
                return new CheatMenuState
                {
                    Title = _menu.Title,
                    Path = _menu.Path,
                    Search = _menu.Query,
                    Buttons = new List<string>(_menu.Labels),
                    Options = _menu.Picker?.Options,
                    OnTop = ScreenManager.Overlay.Top == _menu || ScreenManager.Overlay.Top == _menu.Picker,
                };
            }
        }

        // Opens the menu at a submenu, or showing search results when `search` isn't null.
        public static void Show(string path, string search = null)
        {
            Open();
            _menu?.Show(path, search);
        }

        // Opens the menu on top of everything, or brings the open one back to the top.
        public static void Open()
        {
            if (!Application.isPlaying) return;

            var overlay = ScreenManager.Overlay;
            if (_menu != null)
            {
                _menu.Raise(overlay);
                return;
            }

            _menu = new CheatMenuModal();
            Core.FireAndForget(PushAsync(overlay, _menu));
        }

        private static async System.Threading.Tasks.Task PushAsync(ScreenManager overlay, CheatMenuModal menu)
        {
            try
            {
                await overlay.PushModalAsync(menu);
            }
            catch
            {
                if (_menu == menu) _menu = null;
                throw;
            }
        }

        public static void Close()
        {
            if (_menu == null) return;
            var menu = _menu;
            _menu = null;
            menu.CloseWithPicker();
        }

        // A custom cheat's screen calls this once it has done something, closing the menu under
        // it. One that was backed out of just closes itself.
        public static void Acted() => Close();

        internal static void Finished(bool keepOpen)
        {
            if (keepOpen) _menu?.Refresh();
            else Close();
        }

        internal static void Forget(CheatMenuModal menu)
        {
            if (_menu == menu) _menu = null;
        }
    }
}
