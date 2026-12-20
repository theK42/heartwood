using System.Linq;
using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;

namespace Heartwood.Cheats
{
    // "Cheats" in the Editor's main toolbar, usable in Play mode.
    [InitializeOnLoad]
    internal static class CheatToolbarButton
    {
        private const string Path = "Heartwood/Cheats";

        static CheatToolbarButton()
        {
            EditorApplication.playModeStateChanged += _ => MainToolbar.Refresh(Path);
            EditorApplication.delayCall += ShowOnce;
        }

        // Unity starts custom toolbar elements hidden. Turn this one on the first time a project
        // sees it, and after that leave it to the toolbar's right-click menu.
        private static void ShowOnce()
        {
            var key = $"Heartwood.CheatToolbarShown:{Application.dataPath}";
            if (EditorPrefs.GetBool(key)) return;

            var toolbar = Resources.FindObjectsOfTypeAll<EditorWindow>()
                .FirstOrDefault(w => w.GetType().Name == "MainToolbarWindow");
            if (toolbar == null || !toolbar.TryGetOverlay(Path, out var overlay)) return;

            overlay.displayed = true;
            EditorPrefs.SetBool(key, true);
        }

        [MainToolbarElement(Path, defaultDockPosition = MainToolbarDockPosition.Middle)]
        private static MainToolbarElement Create() =>
            new MainToolbarButton(new MainToolbarContent("Cheats", "Open the cheat menu (in Play mode)"),
                CheatSystem.Open)
            {
                enabled = EditorApplication.isPlaying,
            };
    }
}
