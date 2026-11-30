namespace XuanYu.Editor.Xyv;

public sealed class XyvChannelVisibility
{
    private readonly HashSet<string> _hidden = [];
    private readonly HashSet<string> _solo = [];
    public bool IsSolo => _solo.Count > 0;
    public bool IsHidden(string id) => _hidden.Contains(id);
    public bool IsVisible(string id) => !_hidden.Contains(id) && (!IsSolo || _solo.Contains(id));
    public bool IsListed(string id) => !IsSolo || _solo.Contains(id);
    public void Toggle(IEnumerable<string> ids)
    {
        var items = ids.Distinct().ToArray(); bool hide = items.Any(id => !_hidden.Contains(id));
        SetVisible(items, !hide);
    }
    public void SetVisible(IEnumerable<string> ids, bool visible)
    {
        if (visible) _hidden.ExceptWith(ids); else _hidden.UnionWith(ids);
    }
    public void ToggleSolo(IEnumerable<string> ids)
    {
        if (IsSolo) _solo.Clear(); else _solo.UnionWith(ids.Where(id => !_hidden.Contains(id)));
    }
    public void RestoreAll() { _hidden.Clear(); _solo.Clear(); }
    public void Rebind(IEnumerable<string> ids, bool reset)
    {
        if (reset) { _hidden.Clear(); _solo.Clear(); return; }
        _hidden.IntersectWith(ids); _solo.IntersectWith(ids);
    }
}