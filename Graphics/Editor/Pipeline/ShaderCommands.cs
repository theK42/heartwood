using System;
using System.Collections.Generic;
using System.Linq;
using Unity.Pipeline.Commands;

namespace Heartwood.Rendering
{
    internal static class ShaderCommands
    {
        [CliCommand("heartwood.shaders", "variants", "Count shader variants, before stripping, against the budgets in the shaders' comments (// Variant budget: 2).")]
        private static object Variants(
            [CliArg("folder", "Where to look; empty for Assets and Heartwood's own")] string folder = "",
            [CliArg("all", "Also list shaders that have no budget")] bool all = false,
            [CliArg("strict", "Fail if any is over its budget, for scripts")] bool strict = false)
        {
            var folders = string.IsNullOrEmpty(folder) ? new[] { "Assets", "Packages/com.thek42.heartwood.graphics" } : new[] { folder };
            var reports = ShaderBudget.InspectAll(folders);
            var over = reports.Where(r => r.Over).ToList();
            if (strict && over.Count > 0) throw new InvalidOperationException("Over budget:\n" + string.Join("\n", over));
            return new Dictionary<string, object>
            {
                ["over_budget"] = over.Select(r => r.Path).ToArray(),
                ["without_budget"] = reports.Count(r => r.Budget == null),
                ["shaders"] = reports.Where(r => all || r.Budget != null).Select(r => new Dictionary<string, object>
                {
                    ["path"] = r.Path,
                    ["variants"] = r.Variants,
                    ["budget"] = r.Budget,
                    ["passes"] = r.Passes.Select(p => $"line {p.Line}: {p.Variants} {string.Join("; ", p.Keywords)}".TrimEnd()).ToArray(),
                }).ToArray(),
            };
        }
    }
}
