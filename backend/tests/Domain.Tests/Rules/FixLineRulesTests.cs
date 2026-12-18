using DevMania.Domain.Entities;
using DevMania.Domain.Enums;
using DevMania.Domain.Rules;

namespace DevMania.Domain.Tests.Rules;

public class FixLineRulesTests
{
    [Theory]
    [InlineData("  const total = a + b;")]
    [InlineData("return Math.max(0, valor);")]
    [InlineData("if (cupom === 'FORJA10') valor = valor - 10;")]
    [InlineData("for (const x of lista) total += x;")]
    [InlineData("rodadas++;")]
    public void Statements_AreEligible(string line) => Assert.True(FixLineRules.IsEligible(line));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("// comentário")]
    [InlineData("/* bloco */")]
    [InlineData(" * meio de bloco")]
    [InlineData("}")]
    [InlineData("function soma(a, b) {")]
    [InlineData("return { a, b };")]
    [InlineData("const { precoDe } = require('./precos');")]
    [InlineData("const util = require('./util');")]
    [InlineData("import x from './x';")]
    [InlineData("export const y = 1;")]
    [InlineData("module.exports = soma;")]
    [InlineData("exports.dobro = (x) => x * 2;")]
    [InlineData("'use strict';")]
    [InlineData("else total = 0;")]
    [InlineData("case 'a':")]
    [InlineData("const lista = [")]
    [InlineData("  .map((x) => x * 2)")]
    [InlineData("const soma = a +")]
    public void BlocksImportsAndContinuations_AreNotEligible(string line) => Assert.False(FixLineRules.IsEligible(line));

    [Theory]
    [InlineData(Difficulty.Easy, 2, 1)]
    [InlineData(Difficulty.Medium, 3, 2)]
    [InlineData(Difficulty.Hard, 5, 3)]
    public void BugsAndFiles_PerDifficulty(Difficulty difficulty, int bugs, int files)
    {
        Assert.Equal(bugs, FixLineRules.BugCount(difficulty));
        Assert.Equal(files, FixLineRules.MinFiles(difficulty));
    }

    private static readonly Dictionary<string, string> Files = new()
    {
        ["src/a.js"] = "function a() {\n  const x = 1;\n  return x;\n}\nmodule.exports = { a };",
        ["b.js"] = "// só comentário\nconst y = 2;"
    };

    [Fact]
    public void EligibleLines_KeepTheOriginalLineNumbers()
    {
        var lines = FixProjectLines.Eligible(Files);

        Assert.Equal([("b.js", 2), ("src/a.js", 2), ("src/a.js", 3)], lines.Select(l => (l.Path, l.Line)).ToArray());
    }

    [Fact]
    public void RemoveLines_TakesOnlyTheBugLines()
    {
        var bugs = new[] { new FixBug("src/a.js", 2, "  const x = 1;", [1]) };

        var result = FixVariant.RemoveLines(Files, bugs);

        Assert.Equal("function a() {\n  return x;\n}\nmodule.exports = { a };", result["src/a.js"]);
        Assert.Equal(Files["b.js"], result["b.js"]);
    }

    [Fact]
    public void Variant_RoundTripsTheBugs_AndAppliesThem()
    {
        var bugs = new[] { new FixBug("src/a.js", 3, "  return x;", [2, 3]), new FixBug("b.js", 2, "const y = 2;", [4]) };
        var variant = FixVariant.Create(7, Difficulty.Easy, bugs, DateTime.UtcNow);

        Assert.Equal(bugs.Select(b => (b.Path, b.Line, b.Text)), variant.Bugs().Select(b => (b.Path, b.Line, b.Text)));
        Assert.Equal([2, 3], variant.Bugs()[0].TestIds);
        Assert.DoesNotContain("return x", variant.ApplyTo(Files)["src/a.js"]);
    }

    [Fact]
    public void Variant_RefusesABugThatBreaksNoTest()
    {
        var bugs = new[] { new FixBug("b.js", 2, "const y = 2;", []) };
        Assert.Throws<ArgumentException>(() => FixVariant.Create(1, Difficulty.Easy, bugs, DateTime.UtcNow));
    }

    [Fact]
    public void Variant_RefusesTheSameLineTwice()
    {
        var bugs = new[] { new FixBug("b.js", 2, "x", [1]), new FixBug("b.js", 2, "x", [2]) };
        Assert.Throws<ArgumentException>(() => FixVariant.Create(1, Difficulty.Easy, bugs, DateTime.UtcNow));
    }

    [Fact]
    public void Solved_IsABugWithAllItsTestsPassing()
    {
        var bugs = new[] { new FixBug("a.js", 1, "x", [1, 2]), new FixBug("a.js", 2, "y", [3]), new FixBug("a.js", 3, "z", [2, 4]) };

        Assert.Equal(0, FixVariant.CountSolved(bugs, new HashSet<int> { 1 }));
        Assert.Equal(1, FixVariant.CountSolved(bugs, new HashSet<int> { 1, 2 }));
        Assert.Equal(3, FixVariant.CountSolved(bugs, new HashSet<int> { 1, 2, 3, 4 }));
    }
}
