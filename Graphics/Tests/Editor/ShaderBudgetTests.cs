using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Heartwood.Rendering.Tests
{
    public class ShaderBudgetTests
    {
        private const string Folder = "Packages/com.thek42.heartwood.graphics/Shaders";

        [Test]
        public void EveryShaderHereHasABudgetAndKeepsToIt()
        {
            var reports = ShaderBudget.InspectAll(Folder);
            Assert.IsNotEmpty(reports);
            foreach (var report in reports)
            {
                Assert.IsNotNull(report.Budget, report.ToString());
                Assert.IsFalse(report.Over, report.ToString());
            }
        }

        [Test]
        public void EveryShaderHereCompiles()
        {
            foreach (var report in ShaderBudget.InspectAll(Folder))
                Assert.IsFalse(ShaderUtil.ShaderHasError(AssetDatabase.LoadAssetAtPath<Shader>(report.Path)), report.Path);
        }

        [Test]
        public void CountsEveryCombinationInEveryPass()
        {
            const string source = @"// Variant budget: 20
HLSLINCLUDE
#pragma multi_compile _ SHARED
ENDHLSL
HLSLPROGRAM
#pragma multi_compile_local _ A
#pragma multi_compile_fragment _ B C
#pragma shader_feature_local D
#pragma dynamic_branch _ FREE
// #pragma multi_compile _ COMMENTED
#include_with_pragmas ""More.hlsl""
ENDHLSL
HLSLPROGRAM
ENDHLSL";
            var report = ShaderBudget.Count(source, file => file == "More.hlsl" ? "#pragma multi_compile _ E\n" : null);
            CollectionAssert.AreEqual(new[] { 2 * 2 * 3 * 2 * 2, 2 }, report.Passes.Select(p => p.Variants));
            CollectionAssert.AreEqual(new[] { 5, 13 }, report.Passes.Select(p => p.Line));
            Assert.AreEqual(20, report.Budget);
            Assert.IsTrue(report.Over);
        }
    }
}
