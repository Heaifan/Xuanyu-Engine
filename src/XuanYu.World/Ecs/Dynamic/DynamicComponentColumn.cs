namespace XuanYu.World.Ecs;

internal sealed class DynamicComponentColumn : IComponentColumn
{
    private readonly Dictionary<string, IComponentColumn> _fields;

    public DynamicComponentColumn(DynamicComponentSchema schema) =>
        _fields = schema.Fields.ToDictionary(field => field.Id,
            field => field.CreateColumn(), StringComparer.Ordinal);

    public Span<T> GetColumn<T>(string id) => ((ComponentColumn<T>)_fields[id]).Values;

    public void AppendDefault()
    {
        foreach (IComponentColumn field in _fields.Values) field.AppendDefault();
    }

    public void RemoveAtSwapBack(int row)
    {
        foreach (IComponentColumn field in _fields.Values) field.RemoveAtSwapBack(row);
    }

    public void CopyTo(int row, IComponentColumn target, int targetRow)
    {
        var column = (DynamicComponentColumn)target;
        foreach (var pair in _fields)
            pair.Value.CopyTo(row, column._fields[pair.Key], targetRow);
    }
}