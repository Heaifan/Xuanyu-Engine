using System.Text;
using System.Text.Json;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = new UTF8Encoding(false);
var sources = JsonSerializer.Deserialize<Source[]>(Console.In.ReadToEnd().TrimStart('\uFEFF'))!;
var parts = sources.SelectMany(Parse);
var result = parts.GroupBy(p => (p.Project, p.Type))
    .OrderBy(g => g.Key.Project, StringComparer.Ordinal)
    .ThenBy(g => g.Key.Type, StringComparer.Ordinal)
    .Select(g => new
    {
        g.Key.Project, g.Key.Type,
        Files = g.Select(p => p.Path).Distinct().Count(),
        PhysicalLines = g.GroupBy(p => p.Path).Sum(f => f.First().Lines),
        Paths = Sorted(g.Select(p => p.Path)),
        Directories = Sorted(g.Select(p => p.Path.Contains('/') ? p.Path[..p.Path.LastIndexOf('/')] : p.Path)),
        Imports = Sorted(g.SelectMany(p => p.Imports)),
        Members = Sorted(g.SelectMany(p => p.Members))
    });
Console.Write(JsonSerializer.Serialize(result));

static string[] Sorted(IEnumerable<string> values) => values.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray();

static IEnumerable<Part> Parse(Source source)
{
    var root = CSharpSyntaxTree.ParseText(source.Text).GetCompilationUnitRoot();
    using var reader = new StringReader(source.Text);
    int lines = 0;
    while (reader.ReadLine() != null) lines++;
    foreach (var node in root.DescendantNodes().OfType<TypeDeclarationSyntax>())
    {
        if (!node.Modifiers.Any(m => m.IsKind(SyntaxKind.PartialKeyword))) continue;
        var name = string.Join(".", node.AncestorsAndSelf().Reverse().Select(n => n switch
        {
            TypeDeclarationSyntax t => t.Identifier.ValueText + (t.Arity == 0 ? "" : "~" + t.Arity),
            BaseNamespaceDeclarationSyntax ns => ns.Name.ToString(),
            _ => ""
        }).Where(s => s.Length != 0));
        var imports = root.Usings.Select(u => u.Name?.ToString() ?? u.ToString())
            .Concat(node.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().SelectMany(n => n.Usings).Select(u => u.Name?.ToString() ?? u.ToString()));
        yield return new Part(source.Project, name, source.Path, lines, imports.ToArray(), node.Members.SelectMany(MemberNames).ToArray());
    }
}

static IEnumerable<string> MemberNames(MemberDeclarationSyntax member) => member switch
{
    BaseFieldDeclarationSyntax f => f.Declaration.Variables.Select(v => v.Identifier.ValueText),
    MethodDeclarationSyntax m => [m.Identifier.ValueText],
    PropertyDeclarationSyntax p => [p.Identifier.ValueText],
    EventDeclarationSyntax e => [e.Identifier.ValueText],
    ConstructorDeclarationSyntax c => [c.Identifier.ValueText],
    BaseTypeDeclarationSyntax t => [t.Identifier.ValueText],
    DelegateDeclarationSyntax d => [d.Identifier.ValueText],
    _ => []
};

record Source(string Project, string Path, string Text);
record Part(string Project, string Type, string Path, int Lines, string[] Imports, string[] Members);