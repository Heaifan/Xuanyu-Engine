using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    private static bool HasClip(XElement node) =>
        (string?)node.Attribute("clip-path") is { } clip && clip.Trim() != "none" ||
        ClipStyle(node).Any(part => part.Split(':', 2)[1].Trim() != "none");

    private static IEnumerable<string> ClipStyle(XElement node) =>
        ((string?)node.Attribute("style") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => part.Contains(':') && part.Split(':', 2)[0].Trim() == "clip-path");

    private static void PromoteCompleteClipGroups(HashSet<XElement> selected)
    {
        var groups = selected.SelectMany(n => n.Ancestors()).Distinct()
            .Where(n => n.Name == Ns + "g" && HasClip(n)).OrderByDescending(n => n.Ancestors().Count()).ToArray();
        bool Covered(XElement n) => selected.Contains(n) || n.Name == Ns + "g" &&
            n.Elements().Any(IsLayerElement) && n.Elements().Where(IsLayerElement).All(Covered);
        foreach (var group in groups)
            if (group.Elements().Where(IsLayerElement).All(Covered)) selected.Add(group);
    }

    public bool CanReleaseClip(int index) => Node(_state.Root, index).AncestorsAndSelf().Any(HasClip);

    public void ReleaseClip(int index)
    {
        Edit(root =>
        {
            var owner = Node(root, index).AncestorsAndSelf().FirstOrDefault(HasClip)
                ?? throw new InvalidOperationException("该图层没有裁剪约束。");
            owner.SetAttributeValue("clip-path", null);
            if (owner.Attribute("style") is { } style)
            {
                var parts = style.Value.Split(';', StringSplitOptions.RemoveEmptyEntries);
                string remaining = string.Join(";", parts.Except(ClipStyle(owner)));
                owner.SetAttributeValue("style", remaining.Length == 0 ? null : remaining);
            }
        });
    }
}