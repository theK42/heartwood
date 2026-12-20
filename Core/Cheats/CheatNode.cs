using System;
using System.Collections.Generic;
using UnityEngine;

namespace Heartwood.Cheats
{
    public enum CheatKind { Category, Action, Toggle, Choice, Custom }

    // One entry of the built cheat tree: what the menu, the CLI and tests all read.
    public sealed class CheatNode
    {
        public CheatKind Kind { get; internal set; }

        // Stable, unlike Label: what Path is made of.
        public string Name { get; internal set; }
        public string Path { get; internal set; }
        public string Label { get; internal set; }
        public Color Color { get; internal set; }
        public Color TextColor { get; internal set; }
        public bool KeepOpen { get; internal set; }

        // Toggles only.
        public bool? On { get; internal set; }

        // Choices only.
        public IReadOnlyList<string> Options { get; internal set; }

        // Custom cheats only: what arguments Run takes.
        public string Usage { get; internal set; }

        public IReadOnlyList<CheatNode> Children => ChildList;
        internal readonly List<CheatNode> ChildList = new();

        internal Action Press;
        internal Action<bool> Set;
        internal Action<int> Pick;
        internal Action Open;
        internal Action<string[]> Run;
    }
}
