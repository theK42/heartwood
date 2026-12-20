using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Heartwood.UI;
using UnityEngine;

namespace Heartwood.Cheats
{
    // The list a choice cheat opens.
    internal sealed class CheatPickerModal : Modal
    {
        private readonly string _path;
        private readonly string _title;

        public IReadOnlyList<string> Options { get; }

        public CheatPickerModal(string path, string title, IReadOnlyList<string> options)
        {
            _path = path;
            _title = title;
            Options = options;
        }

        protected override string Address => CheatUI.PickerAddress;
        protected override bool BuildsOwnRoot => true;
        protected override GameObject BuildRoot(Transform parent) => CheatUI.BuildPicker(parent);

        protected override Task SetupAsync(CancellationToken ct)
        {
            var view = Root.GetComponent<View>();
            if (view.HasReference("Safe")) view.GetReference("Safe").AddComponent<SafeAreaFitter>();
            view.SetText("Title", _title);
            view.SetAction("Back", Close);
            view.SetAction("Close", CheatSystem.Close);
            return Task.CompletedTask;
        }

        // Once shown, so the table measures a laid-out viewport.
        protected override Task IntroAsync(CancellationToken ct)
        {
            Canvas.ForceUpdateCanvases();
            var view = Root.GetComponent<View>();
            view.SetTable("Scroll", view.GetReference("RowTemplate"), Options.Count, new TableAdapter
            {
                OnAttach = (row, index, _) =>
                {
                    row.SetText("Label", Options[index]);
                    row.SetAction("Button", () => Choose(Options[index]));
                },
            });
            return Task.CompletedTask;
        }

        private void Choose(string option)
        {
            Close();
            try { CheatSystem.Run(_path, option); }
            catch (Exception e) { Debug.LogException(e); }
        }
    }
}
