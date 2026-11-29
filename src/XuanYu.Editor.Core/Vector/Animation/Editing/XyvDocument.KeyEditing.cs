using System.Xml.Linq;

namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public bool MoveAnimationKeys(int channel, IReadOnlyList<int> keys, double seconds) =>
        MoveAnimationKeys(new Dictionary<int, int[]> { [channel] = keys.ToArray() }, seconds);
    public bool DeleteAnimationKeys(int channel, IReadOnlyList<int> keys) =>
        DeleteAnimationKeys(new Dictionary<int, int[]> { [channel] = keys.ToArray() });
    public bool SetAnimationKeyValue(int channel, int key, string value) =>
        EditKeys(channel, e => e.SetValue(key, value));
    public bool InsertAnimationKey(int channel, double time) =>
        EditKeys(channel, e => e.Insert(time));
    public bool PasteAnimationKeys(int channel, IReadOnlyList<double> times, IReadOnlyList<string> values) =>
        EditKeys(channel, e => e.Paste(times, values));

    public bool MoveAnimationKeys(IReadOnlyDictionary<int, int[]> selection, double seconds) =>
        EditMany(selection, (e, keys) => e.Move(keys, seconds));
    public bool DeleteAnimationKeys(IReadOnlyDictionary<int, int[]> selection) =>
        EditMany(selection, (e, keys) => e.Delete(keys));
    public bool SetAnimationKeyValues(IReadOnlyDictionary<int, int[]> selection, string value) =>
        EditMany(selection, (e, keys) => { foreach (int key in keys) e.SetValue(key, value); });
    private bool EditMany(IReadOnlyDictionary<int, int[]> selection, Action<XyvKeyEdit, int[]> edit)
    {
        var root = new XElement(_state.Root);
        foreach (var pair in selection) EditKeys(root, pair.Key, e => edit(e, pair.Value));
        return Commit(root);
    }
    private bool EditKeys(int index, Action<XyvKeyEdit> edit)
    {
        var root = new XElement(_state.Root);
        EditKeys(root, index, edit);
        return Commit(root);
    }
    private void EditKeys(XElement root, int index, Action<XyvKeyEdit> edit)
    {
        var nodes = root.Descendants().Where(XyvSvgAnimationReader.IsAnimation).ToArray();
        var info = Animations[index];
        var target = root;
        foreach (var part in (info.TargetPath ?? throw new InvalidDataException("动画目标未解析。")).Split('/', StringSplitOptions.RemoveEmptyEntries))
            target = target.Elements().ElementAt(int.Parse(part, System.Globalization.CultureInfo.InvariantCulture));
        var track = XyvTrackReader.Read(info, target, 0);
        var editor = new XyvKeyEdit(nodes[index], track);
        edit(editor); editor.Write();
        XyvTrackReader.Read(XyvSvgAnimationReader.Read(root)[index], target, 0);
    }
}