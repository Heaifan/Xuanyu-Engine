using Avalonia.Controls;
using XuanYu.Core.Geodesy;
using XuanYu.World.Ecs;
using XuanYu.Editor.Preview;
using XuanYu.Editor.UI.Left;
using XuanYu.World;
namespace XuanYu.Editor.UI.Right;
public sealed partial class RightPreviewInspector : RightWorkspacePanel
{
    private readonly PreviewScene _scene;
    private readonly Func<Guid, (double Orthometric, double? AboveGround)?>? _heights;
    private readonly Func<Guid, GeoCoordinate, bool, string?>? _move;
    private RightGeographicPositionEditor? _geoEditor;
    private RightRepresentationEditor? _representationEditor;
    private Guid? _shownId;
    private string? _shownName;
    private bool _shownVisible;
    public RightPreviewInspector(PreviewScene scene,
        Func<Guid, (double Orthometric, double? AboveGround)?>? heights = null,
        Func<Guid, GeoCoordinate, bool, string?>? move = null)
        : base((key, size) => LeftSvgIcon.Create(key, size), entityTabs: true)
    {
        _scene = scene;
        _heights = heights;
        _move = move;
        _scene.Changed += Refresh;
        _scene.TransformHistoryReplayed += RefreshTransform;
        _scene.SpaceChanged += RefreshTransform;
        BindOrganization();
        Refresh();
    }

    internal void RefreshGeographicPosition() => _geoEditor?.RefreshPosition();

    internal void RefreshTransform()
    {
        _shownId = null;
        Refresh();
    }

    public void Refresh()
    {
        PreviewObject? item = _scene.Selected;
        if (item is null)
        {
            if (_shownId is null) return;
            _shownId = null;
            _geoEditor = null;
            ClearOrganization();
            _representationEditor = null;
            _zocStats = null;
            Show(null);
            return;
        }
        if (_shownId == item.Id && _shownName == item.Name &&
            _shownVisible == item.Visible)
        { _representationEditor?.Refresh(); RefreshSpaceHint(item); RefreshZocStats(); return; }
        _shownId = item.Id;
        _shownName = item.Name;
        _shownVisible = item.Visible;
        var snapshot = CreateSnapshot(item);
        Transform current = _scene.World.Find(item.Id)!.Transform;
        var orientation = new RightTransformEditor(current, next =>
            _scene.SetTransform(item.Id, item.IsGeographic
                ? Transform.FromSpatial(_scene.World.GetSpatialPosition(item.Id), next.Rotation, next.Scale) : next),
            dragging => { if (dragging) _scene.BeginTransformEdit(item.Id); else _scene.EndTransformEdit(true); });
        Control editor = orientation;
        _geoEditor = null;
        _spaceHint = null;
        if (item.IsGeographic)
        {
            _geoEditor = new RightGeographicPositionEditor(
                () => _scene.World.GetSpatialPosition(item.Id).ToGeo(),
                () => _heights?.Invoke(item.Id),
                (target, aboveGround) => _move is { } move ? move(item.Id, target, aboveGround)
                    : "当前没有可用的 G07 共享视口。");
            var group = new RightPropertyGroup("地理位置 · WGS84", (key, size) => LeftSvgIcon.Create(key, size));
            group.AddControl(_geoEditor);
            editor = new StackPanel { Spacing = EditorInspectorStyles.GroupGap, Children = { group, orientation,
                new TextBlock { Text = "视口快捷键：G 平移 · R 旋转 · S 缩放 · B 贴地 · F 聚焦",
                    FontSize = 11, TextWrapping = Avalonia.Media.TextWrapping.Wrap } } };
        }
        if (item.Mesh is null) editor = new StackPanel { Spacing = EditorInspectorStyles.GroupGap, Children = { CreateSpaceGroup(item), editor } };
        _representationEditor = PreviewScene.SupportsRepresentation(item)
            ? new RightRepresentationEditor(_scene, item.Id) : null;
        editor = AppendZocGroup(editor);
        Show(snapshot, visible => _scene.SetVisible(item.Id, visible), editor,
            CreateOrganizationGroup(item.Id), _representationEditor, CreateXysGroups(item.Id));
    }
}