using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Heartwood.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Heartwood.Cheats
{
    // The menu. One screen for the whole tree: submenus and search change what its grid shows.
    internal sealed class CheatMenuModal : Modal
    {
        private readonly List<GameObject> _buttons = new();
        private List<string> _path = new();
        private bool _searching;
        private string _query = "";
        private View _view;
        private CheatPickerModal _picker;

        protected override string Address => CheatUI.MenuAddress;
        protected override bool BuildsOwnRoot => true;
        protected override GameObject BuildRoot(Transform parent) => CheatUI.BuildMenu(parent);

        public string Title { get; private set; }
        public string Path => string.Join("/", _path);
        public string Query => _searching ? _query : null;
        public IEnumerable<string> Labels => _buttons.Select(b => b.GetComponent<View>())
            .Select(v => v.GetReference("Label").GetComponent<TMP_Text>().text);
        public CheatPickerModal Picker => _picker != null && _picker.IsPrepared ? _picker : null;

        protected override Task SetupAsync(CancellationToken ct)
        {
            _view = Root.GetComponent<View>();
            if (_view.HasReference("Safe")) _view.GetReference("Safe").AddComponent<SafeAreaFitter>();

            _view.SetAction("Close", CheatSystem.Close);
            _view.SetAction("Back", Back);
            _view.SetAction("Search", () => SetSearch(!_searching));
            _view.SetInputChangedAction("SearchField", query =>
            {
                _query = query;
                Refresh();
            });
            _view.GetReference("SearchField").SetActive(_searching);
            _view.GetReference("SearchField").GetComponent<TMP_InputField>().SetTextWithoutNotify(_query);
            Refresh();
            return Task.CompletedTask;
        }

        // Jumps to a submenu, or to search results when `query` isn't null.
        public void Show(string path, string query)
        {
            _path = string.IsNullOrEmpty(path) ? new List<string>() : path.Split('/').ToList();
            _searching = query != null;
            _query = query ?? "";
            if (_view == null) return;
            var field = _view.GetReference("SearchField");
            field.SetActive(_searching);
            field.GetComponent<TMP_InputField>().SetTextWithoutNotify(_query);
            Refresh();
        }

        private void SetSearch(bool searching)
        {
            Show(Path, searching ? "" : null);
            if (searching) _view.GetReference("SearchField").GetComponent<TMP_InputField>().ActivateInputField();
        }

        private void Back()
        {
            if (_searching)
            {
                SetSearch(false);
                return;
            }

            if (_path.Count > 0) _path.RemoveAt(_path.Count - 1);
            Refresh();
        }

        public void Refresh()
        {
            if (_view == null || Root == null) return;

            var root = CheatSystem.Build();
            var node = root;
            var depth = 0;
            for (; depth < _path.Count; depth++)
            {
                var child = node.ChildList.Find(c => c.Kind == CheatKind.Category && c.Name == _path[depth]);
                if (child == null) break;
                node = child;
            }
            // A submenu that has stopped being available drops back to the nearest one that is.
            _path.RemoveRange(depth, _path.Count - depth);

            var searching = _searching && _query.Length > 0;
            var entries = searching
                ? CheatSystem.All(root).Where(n => n.Label.IndexOf(_query, StringComparison.OrdinalIgnoreCase) >= 0)
                : node.Children;

            Title = _searching ? "Search" : node.Label;
            var title = _view.GetReference("Title");
            title.SetActive(!_searching);
            _view.SetText("Title", Title);
            _view.GetReference("Back").SetActive(_searching || _path.Count > 0);

            foreach (var button in _buttons)
            {
                button.SetActive(false);
                UnityEngine.Object.Destroy(button);
            }
            _buttons.Clear();
            foreach (var entry in entries) AddButton(entry, searching);

            var info = CheatSystem.Info();
            _view.GetReference("Info").SetActive(info.Length > 0);
            _view.SetText("Info", info);
        }

        private void AddButton(CheatNode node, bool showWhere)
        {
            var grid = _view.GetReference("Grid").transform;
            var go = UnityEngine.Object.Instantiate(_view.GetReference("ButtonTemplate"), grid);
            go.name = node.Name;
            go.SetActive(true);
            _buttons.Add(go);

            var label = node.Label;
            var slash = node.Path.LastIndexOf('/');
            if (showWhere && slash >= 0) label += $"\n<size=55%>{node.Path.Substring(0, slash)}</size>";

            var view = go.GetComponent<View>();
            view.SetText("Label", label);
            view.GetReference("Label").GetComponent<TMP_Text>().color = node.TextColor;
            view.GetReference("Button").GetComponent<Image>().color = node.Color;
            var path = node.Path;
            view.SetAction("Button", () => Press(path));
        }

        private void Press(string path)
        {
            try
            {
                // Looked up again, so the delegate belongs to the game as it is now.
                var node = CheatSystem.Find(path);
                switch (node?.Kind)
                {
                    case null:
                        Refresh();
                        break;
                    case CheatKind.Category:
                        Show(path, null);
                        break;
                    case CheatKind.Choice:
                        Pick(node);
                        break;
                    case CheatKind.Custom:
                        node.Open();
                        break;
                    default:
                        CheatSystem.Run(path);
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void Pick(CheatNode node)
        {
            // A second press while the first picker is still loading does nothing.
            if (_picker != null && ScreenManager.Overlay.Contains(_picker)) return;
            _picker?.Dispose();
            _picker = new CheatPickerModal(node.Path, node.Label, node.Options);
            ScreenManager.Overlay.PushModal(_picker);
        }

        public void Raise(ScreenManager overlay)
        {
            if (overlay.Contains(this) && overlay.Top != this && overlay.Top != _picker)
            {
                overlay.BringToFront(this);
                if (_picker != null && overlay.Contains(_picker)) overlay.BringToFront(_picker);
            }
        }

        public void CloseWithPicker()
        {
            if (_picker != null) Core.FireAndForget(ScreenManager.Overlay.CloseAsync(_picker));
            _picker = null;
            Core.FireAndForget(ScreenManager.Overlay.CloseAsync(this));
        }

        public override void Dispose()
        {
            _view = null;
            _buttons.Clear();
            CheatSystem.Forget(this);
            base.Dispose();
        }
    }
}
