using XuanYu.Editor.Source;

namespace XuanYu.Editor.Xyl;

public sealed record XylModelSourceSelection(string Collection, string Name, string Field)
{
    public static XylModelSourceSelection Root(string field) => new("", "", field);
    public bool SameItem(XylModelSourceSelection? other) => other is not null &&
        Collection == other.Collection && Name == other.Name;

    public JsonSourceRange? Find(JsonSourceIndex index)
    {
        if (Collection.Length == 0) return index.Find(Field);
        var item = index.Item([Collection], Name, "name");
        return item is null ? null : index.Find([..item, Field]) ?? index.Find(item);
    }

    public static XylModelSourceSelection? At(JsonSourceIndex index, int caret)
    {
        if (index.At(caret) is not { } range) return null;
        var path = range.Path;
        if (path.Length == 1 && path[0] is ("name" or "description")) return Root(path[0]);
        if (path.Length < 2 || path[0] is not ("parameters" or "outputs")) return null;
        string? name = index.Identity(path[..2], "name");
        return name is null ? null : new(path[0], name, path.Length > 2 ? path[2] : "name");
    }
}