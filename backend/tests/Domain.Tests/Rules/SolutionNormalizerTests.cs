using DevMania.Domain.Enums;
using DevMania.Domain.Solutions;

namespace DevMania.Domain.Tests.Rules;

public class SolutionNormalizerTests
{
    private static CodeShape Js(string code) => SolutionNormalizer.Analyze(code, ProgrammingLanguage.JavaScript, "somaPares");

    [Fact]
    public void NamesSpacesAndComments_DoNotMatter()
    {
        var a = Js("""
            // soma os pares
            function somaPares(lista) {
              let total = 0;
              for (const n of lista) { if (n % 2 === 0) total += n; }
              return total;
            }
            """);
        var b = Js("function somaPares(xs){let acc=0;/* laço */for(const x of xs){if(x%2===0)acc+=x;}return acc;}");

        Assert.Equal(a.Hash, b.Hash);
        Assert.Equal(64, a.Hash.Length);
    }

    [Fact]
    public void DifferentLogic_IsAnotherGroup()
    {
        var loop = Js("function somaPares(l) { let t = 0; for (const n of l) if (n % 2 === 0) t += n; return t; }");
        var functional = Js("const somaPares = l => l.filter(n => n % 2 === 0).reduce((s, n) => s + n, 0);");
        Assert.NotEqual(loop.Hash, functional.Hash);
        Assert.True(functional.UsesFunctional);
        Assert.False(loop.UsesFunctional);
    }

    [Fact]
    public void PropertiesAndTheFunctionName_AreKept()
    {
        var shape = Js("function somaPares(lista) { return lista.length; }");
        Assert.Contains("somaPares", shape.Normalized);
        Assert.Contains(". length", shape.Normalized);
        Assert.DoesNotContain("lista", shape.Normalized);
    }

    [Fact]
    public void StringsAreKept_AndCommentMarkersInsideStringsAreText()
    {
        var a = Js("function somaPares() { return '// não é comentário'; }");
        var b = Js("function somaPares() { return 'outro texto'; }");
        Assert.NotEqual(a.Hash, b.Hash);
        Assert.Contains("'// não é comentário'", a.Normalized);
    }

    [Theory]
    [InlineData("function somaPares(l) { for (const a of l) { for (const b of l) { } } }", true)]
    [InlineData("function somaPares(l) { for (const a of l) { } for (const b of l) { } }", false)]
    [InlineData("function somaPares(l) { while (x) { if (y) { for (;;) {} } } }", true)]
    public void DetectsNestedLoops(string code, bool nested) =>
        Assert.Equal(nested, Js(code).NestedLoop);

    [Fact]
    public void Python_UsesIndentation_ForNestingAndComments()
    {
        var nested = SolutionNormalizer.Analyze("def f(l):\n    for a in l:\n        for b in l:\n            pass\n", ProgrammingLanguage.Python, "f");
        var flat = SolutionNormalizer.Analyze("def f(l):\n    for a in l:\n        pass\n    for b in l:\n        pass\n", ProgrammingLanguage.Python, "f");
        var commented = SolutionNormalizer.Analyze("def f(l):  # soma\n    for a in l:\n        pass\n    for b in l:\n        pass\n", ProgrammingLanguage.Python, "f");

        Assert.True(nested.NestedLoop);
        Assert.False(flat.NestedLoop);
        Assert.Equal(flat.Hash, commented.Hash);
        Assert.NotEqual(nested.Hash, flat.Hash);
    }

    [Fact]
    public void CountsOnlyNonEmptyLines() =>
        Assert.Equal(3, Js("function somaPares() {\n\n  return 1;\n\n}").Lines);
}
