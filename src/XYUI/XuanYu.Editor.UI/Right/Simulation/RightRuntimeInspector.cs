using System.Text.Encodings.Web;
using System.Text.Json;
using Avalonia.Controls;
using XuanYu.Editor.UI.Left;
using XuanYu.Runtime;
using XuanYu.World;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI.Right;

internal sealed class RightRuntimeInspector : RightWorkspacePanel
{
    private static readonly JsonSerializerOptions FieldJson = new()
    { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    internal RightRuntimeInspector() : base((key, size) => LeftSvgIcon.Create(key, size), entityTabs: true) { }

    internal void Refresh(SimulationSession session, Guid? selection)
    {
        if (session.RunningWorld is not { } world) { Show(null); return; }
        var state = new RightInspectorSection("模拟状态", [
            new("状态", session.IsPaused ? "已暂停 · 只读" : "运行中 · 只读"),
            new("基础频率", $"{session.TickRate} Hz"), new("模拟倍速", $"{session.Speed}×"),
            new("累计 Tick", session.TickCount.ToString()), new("模拟时间", $"{session.ElapsedSeconds:0.00} s")]);
        if (selection is not Guid id || world.Find(id) is not { } entity)
        {
            Show(new("运行世界", "Simulation", "只读", "Nodes/file", [state,
                new("实体", [new("数量", world.Entities.Count.ToString())])]));
            return;
        }
        var transform = entity.Transform;
        var p = transform.Spatial;
        var parent = world.GetOrganizationParent(id);
        var snapshot = new RightInspectorSnapshot(entity.Name, "Entity", "运行态 · 只读", "Nodes/file", [
            new("实例", [new("GUID", id.ToString()), new("视口可见", entity.IsVisible ? "是" : "否"),
                new("父实体", parent is Guid upper ? world.Find(upper)!.Name : "无"),
                new("直接子实体", world.GetOrganizationChildren(id).Count.ToString())]),
            new("变换 · " + p.Space, [new("X (m)", $"{p.X:G17}"), new("Y (m)", $"{p.Y:G17}"),
                new("Z (m)", $"{p.Z:G17}"), new("旋转", transform.Rotation.ToString()),
                new("缩放", transform.Scale.ToString())]), state]);
        Show(snapshot, entityEditor: CreateFields(world, id));
    }

    private Control CreateFields(WorldScene world, Guid id)
    {
        var components = world.GetXysComponents(id);
        if (components.Count == 0) return EditorInspectorStyles.Empty("此实体没有 XYS 组件");
        var groups = new List<Control>(components.Count);
        foreach (var component in components)
        {
            var group = CreateGroup("运行属性 · " + component.Name);
            foreach (var field in component.Fields.Values)
            {
                var value = XysSceneValueCodec.Encode(world.ReadXysField(id, component, field));
                group.AddText(field.Name, JsonSerializer.Serialize(value, FieldJson));
            }
            groups.Add(group);
        }
        return EditorInspectorStyles.GroupStack(groups.ToArray());
    }
}