namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftTerrainPanel
{
    private string _query = "";
    internal int VisibleCount => _demRow.IsVisible ? 1 : _tiles.IsVisible && _dataset.IsVisible
        ? _tileRows.Count(t => t.Row.IsVisible) : 0;

    internal void Search(string query)
    {
        _query = query;
        Refresh();
    }

    private void FilterRows()
    {
        bool match = (_mapText.Text ?? "").Contains(_query, StringComparison.OrdinalIgnoreCase);
        bool dataset = match || (_folderText.Text ?? "").Contains(_query, StringComparison.OrdinalIgnoreCase);
        bool any = false;
        foreach (var tile in _tileRows)
        {
            tile.Row.IsVisible = dataset || tile.Entry.TileId.Contains(_query, StringComparison.OrdinalIgnoreCase);
            any |= tile.Row.IsVisible;
        }
        bool searching = _query.Length != 0;
        _demRow.IsVisible = (_expanded || searching) && _tileRows.Count == 0 &&
            (match || _wb.TerrainNodeText.Contains(_query, StringComparison.OrdinalIgnoreCase));
        _dataset.IsVisible = any && (_expanded || searching);
        _tiles.IsVisible = _folderExpanded || searching;
        _mapRow.IsVisible = match || _demRow.IsVisible || _dataset.IsVisible;
        _folderRotation.Angle = _tiles.IsVisible ? 0 : -90;
        _chevronRotation.Angle = _expanded || searching ? 0 : -90;
    }
}
