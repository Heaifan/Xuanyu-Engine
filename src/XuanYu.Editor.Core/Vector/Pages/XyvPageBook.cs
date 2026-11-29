namespace XuanYu.Editor.Xyv;

public sealed class XyvPage(string name, XyvDocument document)
{
    public string Name { get; internal set; } = name;
    public XyvDocument Document { get; } = document;
    public Guid SelectedId { get; set; }
}

public sealed class XyvPageBook
{
    private readonly List<XyvPage> _items = [];
    private int _serial;
    public IReadOnlyList<XyvPage> Items => _items;
    public XyvPage Current { get; private set; }

    public XyvPageBook(XyvDocument initial)
    {
        Current = new XyvPage(NextName(), initial);
        _items.Add(Current);
    }

    public void Add(XyvDocument document, string? name = null)
    {
        Current = new XyvPage(string.IsNullOrWhiteSpace(name) ? NextName() : name.Trim(), document);
        _items.Add(Current);
    }

    public void Select(XyvPage page)
    {
        if (!_items.Contains(page)) throw new ArgumentException("页面不存在。", nameof(page));
        Current = page;
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("页名不能为空。", nameof(name));
        Current.Name = name.Trim();
    }

    public void RemoveCurrent()
    {
        if (_items.Count == 1) throw new InvalidOperationException("至少保留一个页面。");
        int index = _items.IndexOf(Current);
        _items.RemoveAt(index);
        Current = _items[Math.Min(index, _items.Count - 1)];
    }

    private string NextName() => $"页面 {++_serial}";
}