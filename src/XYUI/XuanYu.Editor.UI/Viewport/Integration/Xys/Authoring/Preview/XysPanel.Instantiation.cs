using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using System.Numerics;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private const int PreviewEntityLimit = 10000;
    private void ShowInstantiationPreview(XysTemplate definition) => RenderInstancePreview(definition, null, null);
    private void GenerateInstancePreview() => Run(() =>
    {
        RequireValidSource(); var package = _document.Package; var definition = package.Templates[_resource];
        if (definition.EntityCount > PreviewEntityLimit) { Status("\u5B9E\u4F8B\u6570\u91CF\u8D85\u8FC7\u4EA4\u4E92\u9884\u89C8\u4E0A\u9650\uFF0810,000\uFF09\u3002"); return; }
        var world = new EcsWorld(); package.Register(world); var result = package.Instantiate(world, definition.Id);
        _rows.Children.Clear(); _rows.Children.Add(EntityObjectHead(definition)); AddTemplateTabs();
        RenderInstancePreview(definition, world, result);
        InspectPreviewNode(Root, new PreviewNode(definition, null, null, "", definition.Name, result.Instances[0]), world);
        NavigatePreviewSource(definition.Id, "");
        string message = $"\u5B9E\u4F8B\u9884\u89C8\u5B8C\u6210\uFF1A{definition.Name} \u00B7 {world.Count} \u4E2A\u5B9E\u4F53";
        Console.WriteLine("[XYS/\u5B9E\u4F8B\u9884\u89C8] " + message); Status(message);
    });
    private void RenderInstancePreview(XysTemplate definition, EcsWorld? world, XysInstantiation? result)
    {
        bool generated = result is not null;
        BigInteger leaves = result is null ? PreviewLeafCount(definition) : CountInstanceLeaves(result);
        var stats = new Grid { ColumnDefinitions = new("*,*,*"), ColumnSpacing = EditorSpacing.Md, Margin = new Thickness(0,EditorSpacing.Lg,0,0) };
        Place(stats, PreviewStat("\u9884\u8BA1\u5C55\u5F00", definition.EntityCount.ToString()), 0);
        Place(stats, PreviewStat("\u5B9E\u9645\u751F\u6210", world?.Count.ToString() ?? "\u2014"), 0, 1);
        Place(stats, PreviewStat("\u53F6\u5B50\u5B9E\u4F53", leaves.ToString()), 0, 2); _rows.Children.Add(stats);
        var body = new StackPanel(); var tools = new WrapPanel { Margin = new Thickness(EditorSpacing.Lg,EditorSpacing.Lg,EditorSpacing.Lg,EditorSpacing.Md) };
        tools.Children.Add(LabeledCommand(generated ? "\u91CD\u65B0\u751F\u6210" : "\u751F\u6210 ECS \u9884\u89C8", "M4 2 L14 8 4 14 Z", GenerateInstancePreview));
        if (generated)
        {
            var clear = IconCommand("\u6E05\u9664\u5B9E\u4F8B\u9884\u89C8", "M3 3 L13 13 M13 3 L3 13", () => Refresh(false));
            clear.Margin = new Thickness(EditorSpacing.Xs,0,0,0); tools.Children.Add(clear);
        }
        var status = PropertyText(generated ? "\u5DF2\u751F\u6210 \u00B7 \u53EA\u8BFB" : "\u5C1A\u672A\u751F\u6210", 11, EditorTheme.TextSub);
        status.Margin = new Thickness(EditorSpacing.Md,0,0,0); tools.Children.Add(status); body.Children.Add(tools);
        body.Children.Add(new Border { Child = EntityColumns(PropertyText("\u5B9E\u4F8B\u8282\u70B9",12,EditorTheme.TextSub), "\u6765\u6E90\u6A21\u677F", "\u7C7B\u578B", true),
            Height = 28, Padding = new Thickness(EditorSpacing.Md,0), Background = EditorTheme.PanelHeaderBg,
            BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(0,1,0,1) });
        if (definition.EntityCount <= PreviewEntityLimit)
        {
            var root = result is null ? BuildExpectedPreview(definition) : BuildGeneratedPreview(result, world!);
            AddTree(body, [root], root.Key, $"main/{_resource}/preview", definition.EntityCount <= 100, definitionColumns: true);
        }
        else body.Children.Add(Hint("\u8D85\u8FC7\u4EA4\u4E92\u9884\u89C8\u4E0A\u9650\uFF0810,000\uFF09\uFF0C\u4EC5\u663E\u793A\u7EDF\u8BA1\u3002"));
        var total = world is null ? definition.EntityCount : new BigInteger(world.Count);
        var note = Hint($"\u5C55\u5F00\u542B\u6839\u8282\u70B9 \u00B7 \u7EC4\u7EC7 {total - leaves} / \u53F6\u5B50 {leaves}");
        note.Margin = new Thickness(EditorSpacing.Lg,EditorSpacing.Md,EditorSpacing.Lg,EditorSpacing.Lg); note.FontSize = 11; body.Children.Add(note);
        var card = PropertyCard("\u5B9E\u4F8B\u7ED3\u6784", "entity.preview", body);
        card.Margin = new Thickness(0,12,0,0); _rows.Children.Add(card);
        _rows.Children.Add(PropertyNote(generated ? "\u4E34\u65F6 ECS \u6570\u636E\u53EA\u8BFB\uFF0C\u4E0D\u5199\u5165\u6A21\u677F\u6216\u6B63\u5F0F\u4E16\u754C\u3002" : "\u6B64\u6811\u4E3A\u9884\u8BA1\u7ED3\u6784\uFF0C\u751F\u6210\u540E\u624D\u663E\u793A ECS \u5B9E\u9645\u6570\u636E\u3002"));
    }
    private static Control PreviewStat(string title, string value)
    {
        var body = new StackPanel { Spacing = EditorSpacing.Xs };
        body.Children.Add(PropertyText(title, 11, EditorTheme.TextSub));
        var number = PropertyText(value, 22, EditorTheme.TextMain, true); ToolTip.SetTip(number,value); body.Children.Add(number);
        var frame = EditorContainerLayout.Frame(body); frame.Padding = new Thickness(EditorSpacing.Lg,EditorSpacing.Md); return frame;
    }
    private BigInteger PreviewLeafCount(XysTemplate definition)
    {
        var cache = new Dictionary<string,BigInteger>(StringComparer.Ordinal);
        BigInteger Count(XysTemplate template)
        {
            if (cache.TryGetValue(template.Id, out var count)) return count;
            count = template.Members.Count == 0 ? BigInteger.One : template.Members.Aggregate(BigInteger.Zero,
                (sum,m) => sum + Count(_document.Package.Templates[m.TemplateId]));
            return cache[template.Id] = count;
        }
        return Count(definition);
    }
    private static int CountInstanceLeaves(XysInstantiation result)
    {
        var parents = result.Instances.Where(i => i.Parent.HasValue).Select(i => i.Parent!.Value).ToHashSet();
        return result.Instances.Count(i => !parents.Contains(i.Entity));
    }
}