using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Heartwood.Cheats
{
    // What a builder registered with CheatSystem.Add fills in. Builders run again each time the tree
    // is wanted (menu opened or refreshed, CLI command), so plain `if`s give context-dependent
    // cheats and labels computed inline stay current.
    public sealed class CheatMenu
    {
        public static readonly Color CategoryColor = new(0.20f, 0.33f, 0.62f);
        public static readonly Color ActionColor = new(0.30f, 0.32f, 0.38f);
        public static readonly Color OnColor = new(0.16f, 0.52f, 0.28f);
        public static readonly Color OffColor = new(0.55f, 0.22f, 0.22f);

        private readonly CheatNode _node;

        internal CheatMenu(CheatNode node) => _node = node;

        // Naming an existing category adds to it, so separate builders can share one.
        public void Category(string name, Action<CheatMenu> build, Color? color = null, Color? textColor = null)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            var node = _node.ChildList.Find(c => c.Name == name && c.Kind == CheatKind.Category);
            var added = node == null;
            if (added) node = Add(CheatKind.Category, name, color ?? CategoryColor, textColor, true);
            build(new CheatMenu(node));
            // A category whose contents are all unavailable right now isn't shown.
            if (added && node.ChildList.Count == 0) _node.ChildList.Remove(node);
        }

        public void Cheat(string name, Color color, Action action, Color? textColor = null,
            bool keepOpen = false) => Cheat(name, action, color, textColor, keepOpen);

        // Closes the menu once it has run, unless keepOpen.
        public void Cheat(string name, Action action, Color? color = null, Color? textColor = null,
            bool keepOpen = false)
        {
            var node = Add(CheatKind.Action, name, color ?? ActionColor, textColor, keepOpen);
            node.Press = action ?? throw new ArgumentNullException(nameof(action));
        }

        // Shows "name: On" or "name: Off" in the matching color, and stays open.
        public void Toggle(string name, Func<bool> get, Action<bool> set, Color? onColor = null,
            Color? offColor = null, Color? textColor = null, string onText = "On", string offText = "Off",
            bool keepOpen = true)
        {
            if (get == null) throw new ArgumentNullException(nameof(get));
            var on = get();
            var node = Add(CheatKind.Toggle, name, on ? onColor ?? OnColor : offColor ?? OffColor,
                textColor, keepOpen);
            node.Label = $"{name}: {(on ? onText : offText)}";
            node.On = on;
            node.Set = set ?? throw new ArgumentNullException(nameof(set));
        }

        // Opens a list to pick from. Backing out of the list leaves the menu as it was.
        public void Choose<T>(string name, IEnumerable<T> options, Action<T> pick,
            Func<T, string> label = null, Color? color = null, Color? textColor = null, bool keepOpen = false)
        {
            if (pick == null) throw new ArgumentNullException(nameof(pick));
            var values = options.ToList();
            var node = Add(CheatKind.Choice, name, color ?? ActionColor, textColor, keepOpen);
            node.Options = values.Select(v => label != null ? label(v) : v.ToString()).ToList();
            node.Pick = i => pick(values[i]);
        }

        // A cheat with UI of its own. `open` pushes a screen onto ScreenManager.Overlay; when
        // that screen acts, it calls CheatSystem.Acted(). `run` does the same job from arguments,
        // without UI, for the CLI.
        public void Custom(string name, Action open, Action<string[]> run = null, string usage = null,
            Color? color = null, Color? textColor = null, bool keepOpen = false)
        {
            var node = Add(CheatKind.Custom, name, color ?? ActionColor, textColor, keepOpen);
            node.Open = open ?? throw new ArgumentNullException(nameof(open));
            node.Run = run;
            node.Usage = usage;
        }

        private CheatNode Add(CheatKind kind, string name, Color color, Color? textColor, bool keepOpen)
        {
            if (string.IsNullOrEmpty(name) || name.Contains("/"))
                throw new ArgumentException($"A cheat name must be non-empty and without '/': '{name}'.");
            if (_node.ChildList.Exists(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidOperationException($"'{name}' is already in '{_node.Path}'.");

            var node = new CheatNode
            {
                Kind = kind,
                Name = name,
                Label = name,
                Path = _node.Path.Length == 0 ? name : $"{_node.Path}/{name}",
                Color = color,
                TextColor = textColor ?? Color.white,
                KeepOpen = keepOpen,
            };
            _node.ChildList.Add(node);
            return node;
        }
    }
}
