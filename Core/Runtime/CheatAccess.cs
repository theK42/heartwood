using System;

namespace Heartwood
{
    // What game code can say about cheats whether or not they are compiled in: the menu itself
    // lives in Heartwood.Cheats, which only builds with HEARTWOOD_CHEATS defined.
    public static class CheatAccess
    {
        internal static Action Opener { get; set; }

        public static bool Available => Opener != null;

        public static void Open() => Opener?.Invoke();
    }
}
