using Avalonia;
using Avalonia.Input;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylMathPanel
{
    private void WireReferenceDrop()
    {
        DragDrop.SetAllowDrop(_graphCanvas, true);
        DragDrop.AddDragOverHandler(_graphCanvas, (_, e) =>
        {
            e.DragEffects = _commands?.MathModelDragPath(e.DataTransfer) is not null ? DragDropEffects.Copy : DragDropEffects.None;
            e.Handled = true;
        });
        DragDrop.AddDropHandler(_graphCanvas, (_, e) =>
        {
            e.Handled = true; e.DragEffects = DragDropEffects.None;
            if (_commands?.MathModelDragPath(e.DataTransfer) is not { } path) return;
            Run(() => { AddReference(path, _graphCanvas.ToDocument(e.GetPosition(_graphCanvas))); e.DragEffects = DragDropEffects.Copy; });
        });
    }
    private void AddSelectedReference()
    {
        if (_commands?.SelectedNode is not { } node || !ProjectResourceTypes.IsXylModel(node.Kind))
            throw new InvalidOperationException("请先在左侧选择一个数学模型资产。");
        AddReference(node.Path);
    }
    private void AddReference(string path, Point? position = null)
    {
        RequireSource(); var (id, model) = ResourcesOfModel.OpenXylModel(path);
        if (id == _session.AssetId) throw new InvalidOperationException("模型不能引用自身。");
        var definition = XylMathReferenceInsertion.Add(_session.Definition, id, model, Path.GetFileNameWithoutExtension(path));
        _session.ApplyDefinition(definition);
        var key = (XylMathNodeKind.Reference, definition.Formulas[^1].Name);
        if (position is Point p) _positions[key] = new Point(Math.Max(0, p.X), Math.Max(0, p.Y));
        _graphSelection = key; Refresh(true);
        _status("已添加模型调用：" + definition.Formulas[^1].Name + " = " + definition.Formulas[^1].Expression);
    }
}