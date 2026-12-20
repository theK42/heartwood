using System;
using System.Linq;
using Unity.Pipeline.Commands;
using UnityEngine;
using UnityEngine.Scripting;

// Nothing references this assembly, so ask for it to be kept in stripped builds.
[assembly: AlwaysLinkAssembly]

namespace Heartwood.Cheats
{
    // The cheats from the Unity CLI and MCP, with or without the menu open. There is a server to
    // answer only where com.unity.pipeline runs one: the Editor and desktop development players.
    [Preserve]
    internal static class CheatCommands
    {
        [Preserve]
        [CliCommand("heartwood.cheats", "list", "Every cheat available right now, with its path, state and options.")]
        private static object List()
        {
            RequirePlaying();
            return new
            {
                cheats = CheatSystem.All().Where(n => n.Kind != CheatKind.Category).Select(n => new
                {
                    path = n.Path,
                    kind = n.Kind.ToString(),
                    label = n.Label,
                    on = n.On,
                    options = n.Options,
                    usage = n.Usage,
                }).ToArray(),
                info = CheatSystem.Info(),
            };
        }

        [Preserve]
        [CliCommand("heartwood.cheats", "run", "Run a cheat, without needing the menu.")]
        private static object Run(
            [CliArg("path", "As listed, e.g. Table/Mask")] string path,
            [CliArg("value", "A choice's option, a toggle's on or off (omit to flip), or a custom cheat's arguments")]
            string value = null)
        {
            RequirePlaying();
            CheatSystem.Run(path, value);
            var after = CheatSystem.Find(path);
            return new { ran = path, label = after?.Label, on = after?.On };
        }

        [Preserve]
        [CliCommand("heartwood.cheats", "open", "Open the cheat menu, optionally at a submenu or showing search results.")]
        private static object Open(
            [CliArg("path", "A category path")] string path = null,
            [CliArg("search", "Search text")] string search = null)
        {
            RequirePlaying();
            CheatSystem.Show(path, search);
            return State();
        }

        [Preserve]
        [CliCommand("heartwood.cheats", "close", "Close the cheat menu.")]
        private static object Close()
        {
            RequirePlaying();
            CheatSystem.Close();
            return State();
        }

        [Preserve]
        [CliCommand("heartwood.cheats", "state", "What the cheat menu is showing, and both screen stacks.")]
        private static object State()
        {
            RequirePlaying();
            var menu = CheatSystem.State;
            return new
            {
                open = CheatSystem.IsOpen,
                title = menu?.Title,
                path = menu?.Path,
                search = menu?.Search,
                buttons = menu?.Buttons,
                options = menu?.Options,
                onTop = menu?.OnTop,
                gameScreens = UI.ScreenManager.Instance.Screens.Select(s => s.GetType().Name).ToArray(),
                overlayScreens = UI.ScreenManager.Overlay.Screens.Select(s => s.GetType().Name).ToArray(),
            };
        }

        private static void RequirePlaying()
        {
            if (!Application.isPlaying)
                throw new InvalidOperationException("The game isn't running.");
        }
    }
}
