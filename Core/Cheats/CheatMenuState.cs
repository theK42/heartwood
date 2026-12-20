using System.Collections.Generic;

namespace Heartwood.Cheats
{
    public sealed class CheatMenuState
    {
        public string Title;
        public string Path;
        public string Search;
        public List<string> Buttons;
        public IReadOnlyList<string> Options; // of the open picker, if there is one
        public bool OnTop;                    // false with an error popup over it
    }
}
