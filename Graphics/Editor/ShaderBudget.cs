using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;

namespace Heartwood.Rendering
{
    // Counts a shader's variants from its source, and compares them with the budget written there as a comment:
    //   // Variant budget: 2
    // Every combination of keywords in every pass counts, before any stripping: what a build could come to, whatever its
    // settings. dynamic_branch keywords are free. A shader without a budget is counted but never over it.
    public static class ShaderBudget
    {
        public class Pass
        {
            public int Line;     // of its program, in the file
            public int Variants; // the product of the below
            public List<string> Keywords = new(); // a pragma each
        }

        public class Report
        {
            public string Path;
            public int? Budget;
            public List<Pass> Passes = new();
            public int Variants => Passes.Sum(p => p.Variants);
            public List<string> Unknown = new(); // pragmas it can't count, such as Unity's own multi_compile_fwdbase
            public bool Over => Variants > Budget || (Budget != null && Unknown.Count > 0);

            public override string ToString() =>
                $"{Path}: {Variants} variants, budget {Budget?.ToString() ?? "none"}" +
                (Unknown.Count > 0 ? $", not counting {string.Join(", ", Unknown)}" : "") +
                string.Concat(Passes.Select(p => $"\n  line {p.Line}: {p.Variants}  {string.Join("; ", p.Keywords)}"));
        }

        private static readonly Regex BudgetLine = new(@"Variant budget:\s*(\d+)");
        private static readonly Regex Comments = new(@"//[^\r\n]*|/\*.*?\*/", RegexOptions.Singleline);
        private static readonly Regex Programs = new(
            @"\b(HLSLINCLUDE|CGINCLUDE|HLSLPROGRAM|CGPROGRAM)\b(.*?)\b(?:ENDHLSL|ENDCG)\b", RegexOptions.Singleline);
        private static readonly Regex Pragmas = new(
            @"^[ \t]*#[ \t]*(?:pragma[ \t]+(?<pragma>(?:multi_compile|shader_feature)\w*)(?<rest>[^\r\n]*)|include_with_pragmas[ \t]+""(?<include>[^""]+)"")",
            RegexOptions.Multiline);

        // Shaders in these folders, such as "Assets" or "Packages/com.thek42.heartwood.graphics".
        public static List<Report> InspectAll(params string[] folders) =>
            AssetDatabase.FindAssets("t:Shader", folders).Select(AssetDatabase.GUIDToAssetPath).Distinct()
                .Where(p => p.EndsWith(".shader")).OrderBy(p => p, StringComparer.Ordinal).Select(Inspect).ToList();

        public static Report Inspect(string assetPath)
        {
            var file = FileUtil.GetPhysicalPath(assetPath);
            var report = Count(File.ReadAllText(file), include => Read(include, Path.GetDirectoryName(file)));
            report.Path = assetPath;
            return report;
        }

        private static string Read(string include, string folder)
        {
            var path = include.StartsWith("Packages/") || include.StartsWith("Assets/")
                ? FileUtil.GetPhysicalPath(include)
                : Path.Combine(folder, include);
            return File.Exists(path) ? File.ReadAllText(path) : throw new FileNotFoundException($"Can't find {include}, included with pragmas.");
        }

        // read: the source of a file included with pragmas.
        internal static Report Count(string source, Func<string, string> read)
        {
            var report = new Report();
            var budget = BudgetLine.Match(source);
            if (budget.Success) report.Budget = int.Parse(budget.Groups[1].Value);

            // Comments go, but not their line breaks, for the line numbers.
            var code = Comments.Replace(source, m => new string('\n', m.Value.Count(c => c == '\n')));
            var shared = new Pass { Variants = 1 };
            foreach (Match program in Programs.Matches(code))
            {
                if (program.Groups[1].Value.EndsWith("INCLUDE"))
                {
                    Collect(program.Groups[2].Value, shared, report, read, 0);
                    continue;
                }

                var pass = new Pass
                {
                    Line = code.Take(program.Index).Count(c => c == '\n') + 1,
                    Variants = shared.Variants,
                    Keywords = new List<string>(shared.Keywords),
                };
                Collect(program.Groups[2].Value, pass, report, read, 0);
                report.Passes.Add(pass);
            }

            return report;
        }

        private static void Collect(string code, Pass pass, Report report, Func<string, string> read, int depth)
        {
            if (depth > 16) throw new InvalidOperationException("Files included with pragmas include each other.");
            foreach (Match match in Pragmas.Matches(code))
            {
                if (match.Groups["include"].Success)
                {
                    var text = Comments.Replace(read(match.Groups["include"].Value), "");
                    Collect(text, pass, report, read, depth + 1);
                    continue;
                }

                var pragma = match.Groups["pragma"].Value;
                var keywords = match.Groups["rest"].Value.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                var options = Options(pragma, keywords.Length);
                if (options == 0)
                {
                    report.Unknown.Add(pragma);
                    continue;
                }

                pass.Variants *= options;
                pass.Keywords.Add($"{pragma} {string.Join(" ", keywords)}".TrimEnd() + $" ({options})");
            }
        }

        // 0 if it can't tell.
        private static int Options(string pragma, int keywords)
        {
            if (keywords == 0)
                return pragma switch
                {
                    "multi_compile_fog" => 4,
                    "multi_compile_instancing" or "multi_compile_particles" or "multi_compile_shadowcaster" => 2,
                    _ => 0,
                };
            // One keyword alone is a choice of it or nothing for shader_feature, and no choice for multi_compile.
            return keywords == 1 && pragma.StartsWith("shader_feature") ? 2 : keywords;
        }
    }
}
