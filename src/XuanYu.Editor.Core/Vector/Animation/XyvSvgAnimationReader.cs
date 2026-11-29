using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

internal static class XyvSvgAnimationReader
{
    private static readonly XNamespace Ns = "http://www.w3.org/2000/svg";
    private static readonly XNamespace XLink = "http://www.w3.org/1999/xlink";

    internal static bool IsAnimation(XElement node) => node.Name.Namespace == Ns &&
        node.Name.LocalName is "animate" or "animateTransform" or "animateMotion" or "animateColor" or "set";

    internal static IReadOnlyList<XyvAnimationInfo> Read(XElement root)
    {
        RejectDeferredContent(root);
        return Array.AsReadOnly(root.Descendants().Where(IsAnimation).Select(node => ReadOne(root, node)).ToArray());
    }

    internal static XElement BaseFrame(XElement root)
    {
        var copy = new XElement(root);
        copy.Descendants().Where(IsAnimation).Remove();
        return copy;
    }

    private static XyvAnimationInfo ReadOne(XElement root, XElement node)
    {
        string? A(string key) => (string?)node.Attribute(key);
        var target = ResolveTarget(root, node);
        Guid? layerId = Guid.TryParse((string?)target?.Attribute("data-xyv-id"), out var id) ? id : null;
        string? duration = A("dur");
        string kind = node.Name.LocalName;
        var attributes = new ReadOnlyDictionary<string, string>(node.Attributes()
            .Where(a => !a.IsNamespaceDeclaration).ToDictionary(a => a.Name.ToString(), a => a.Value));
        string[] values = A("values")?.Split(';', StringSplitOptions.TrimEntries) ?? [];
        return new(kind, (string?)target?.Attribute("id"), layerId, ElementPath(target), A("attributeName"),
            A("begin") ?? "0s", duration, Seconds(duration),
            A("calcMode") ?? (kind == "animateMotion" ? "paced" : kind == "set" ? "discrete" : "linear"),
            Array.AsReadOnly(values), attributes, node.ToString(SaveOptions.DisableFormatting));
    }

    private static XElement? ResolveTarget(XElement root, XElement node)
    {
        string? href = (string?)node.Attribute("href") ?? (string?)node.Attribute(XLink + "href");
        if (href is null) return node.Parent;
        if (!href.StartsWith('#') || href.Length < 2) return null;
        var targets = root.DescendantsAndSelf().Where(e => (string?)e.Attribute("id") == href[1..]).Take(2).ToArray();
        return targets.Length == 1 ? targets[0] : null;
    }

    private static string? ElementPath(XElement? node) => node is null ? null : "/" +
        string.Join("/", node.AncestorsAndSelf().Reverse().Skip(1).Select(e => e.ElementsBeforeSelf().Count()));

    internal static double? Seconds(string? raw)
    {
        if (raw is null) return null;
        string value = raw.Trim();
        double factor = 1;
        foreach (var (suffix, scale) in new (string, double)[] { ("ms", .001), ("min", 60), ("h", 3600), ("s", 1) })
        {
            if (!value.EndsWith(suffix, StringComparison.Ordinal)) continue;
            value = value[..^suffix.Length]; factor = scale; break;
        }
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number)) return null;
        double seconds = number * factor;
        return double.IsFinite(seconds) && seconds >= 0 ? seconds : null;
    }

    private static void RejectDeferredContent(XElement root)
    {
        const string cssAnimation = @"@(?:-webkit-)?keyframes\b|(?:^|[;{])\s*(?:-webkit-)?(?:animation|transition)(?:-[\w-]+)?\s*:";
        foreach (var node in root.DescendantsAndSelf())
        {
            if (node.Name == Ns + "script")
                throw new InvalidDataException("SVG 包含 JavaScript，当前版本不执行或导入脚本动画；原文件未修改。");
            string css = node.Name == Ns + "style" ? node.Value : (string?)node.Attribute("style") ?? "";
            if (Regex.IsMatch(css, cssAnimation, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                throw new InvalidDataException("SVG 包含 CSS 动画或过渡，当前版本尚未支持导入；原文件未修改。");
        }
    }
}