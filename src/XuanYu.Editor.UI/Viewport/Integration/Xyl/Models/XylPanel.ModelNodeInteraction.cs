using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void WireNodeDrag(Control header, Border node, XylModelSourceSelection key)
    {
        IPointer? pointer = null;
        Vector offset = default;
        header.PointerPressed += (_, e) =>
        {
            if (!e.GetCurrentPoint(header).Properties.IsLeftButtonPressed) return;
            _nodeCanvas.Focus(); SelectModelItem(key);
            offset = _nodeCanvas.ToDocument(e.GetPosition(_nodeCanvas)) - EditorCanvas2D.AreaOf(node).TopLeft;
            pointer = e.Pointer; pointer.Capture(header); e.Handled = true;
        };
        header.PointerMoved += (_, e) =>
        {
            if (pointer != e.Pointer) return;
            var p = _nodeCanvas.ToDocument(e.GetPosition(_nodeCanvas)) - offset;
            if (_snapNodes) p = new Point(Math.Round(p.X / 20) * 20, Math.Round(p.Y / 20) * 20);
            p = new Point(Math.Max(0, p.X), Math.Max(0, p.Y));
            _nodePositions[(key.Collection, key.Name)] = p;
            _nodeCanvas.MoveItem(node, p); RefreshNodeLinks(); e.Handled = true;
        };
        header.PointerReleased += (_, e) =>
        {
            if (pointer != e.Pointer || e.GetCurrentPoint(header).Properties.IsLeftButtonPressed) return;
            pointer = null; e.Pointer.Capture(null); e.Handled = true;
        };
        header.PointerCaptureLost += (_, _) => pointer = null;
    }
    private void RefreshNodeLinks()
    {
        var inputs = _previewNodes.Where(n => n.Key.Collection == "parameters").ToDictionary(n => n.Key.Name, n => n.Node, StringComparer.Ordinal);
        var links = new List<(Point From, Point To)>();
        _nodeLinkItems.Clear();
        foreach (var (key, node) in _previewNodes.Where(n => n.Key.Collection == "outputs"))
        {
            var target = EditorCanvas2D.AreaOf(node);
            var dependencies = _nodeDependencies[key.Name];
            for (int i = 0; i < dependencies.Length; i++)
            {
                if (!inputs.TryGetValue(dependencies[i], out var input)) continue;
                var source = EditorCanvas2D.AreaOf(input);
                links.Add((new Point(source.Right, source.Top + 45), new Point(target.Left, target.Top + 45 + i * 24)));
                _nodeLinkItems.Add((dependencies[i], key.Name));
            }
        }
        _nodeCanvas.SetConnections(links); UpdateNodeStatus();
    }
    private void EditNodeFormula(XylModelSourceSelection key) => Run(() =>
    {
        RequireClean(); var row = _outputRows.Single(r => r.Identifier == key.Name); EditModelFormula(row);
    });
    private void EditNodeParameter(XylModelSourceSelection key) => Run(() =>
    {
        RequireClean(); SelectModelItem(key with { Field = "defaultValue" });
        var parameter = _document.Model.Definition.Parameters.Single(p => p.Name == key.Name);
        var text = new TextBox { Text = XylEditRow.FormatValue(parameter.DefaultValue), MinWidth = 240 };
        var boolean = EditorPropertyChoices.Choice(["false", "true"], parameter.DefaultValue.IsBoolean && parameter.DefaultValue.AsBoolean() ? 1 : 0);
        Control input = parameter.DefaultValue.IsBoolean ? boolean : text;
        ShowModelEditor("默认值 · " + key.Name, input, () =>
        {
            RequireClean();
            var row = _parameterRows.Single(r => r.Identifier == key.Name);
            string value = parameter.DefaultValue.IsBoolean ? (boolean.SelectedIndex == 1 ? "true" : "false") : text.Text ?? "";
            var replacement = (row.Snapshot() with { Value = value }).ToParameter();
            if (replacement.DefaultValue.IsBoolean != parameter.DefaultValue.IsBoolean)
                throw new FormatException("请保持参数类型；类型切换请使用表格。");
            var model = _document.Model.Definition;
            _document.ApplyDefinition(model with { Parameters = model.Parameters.Select(p => p.Name == key.Name ? replacement : p).ToArray() });
            Refresh(true);
        });
    });
}