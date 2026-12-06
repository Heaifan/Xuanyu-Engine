using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Pages;

namespace XuanYu.Editor.UI;

internal sealed class WorkspaceHistoryCommands
{
    private readonly Workbench _wb;
    private XyvPanel? _xyv;
    private readonly Window _owner;
    private readonly MenuItem _undo = new() { InputGesture = new KeyGesture(Key.Z, KeyModifiers.Control) };
    private readonly MenuItem _redo = new() { InputGesture = new KeyGesture(Key.Y, KeyModifiers.Control) };
    private bool EntityEditor => _owner is EditorWindow { IsWorldEntityView: true };

    public WorkspaceHistoryCommands(Window owner, Workbench wb)
    {
        _owner = owner; _wb = wb;
        if (owner is EditorWindow editor)
        {
            editor.VectorEditorChanged += () => BindVector(editor.VectorEditor);
            editor.WorldEntityViewChanged += Refresh;
            BindVector(editor.VectorEditor);
        }
        _undo.Click += (_, _) => Run(false); _redo.Click += (_, _) => Run(true);
        owner.KeyDown += OnKeyDown;
        owner.AddHandler(InputElement.KeyDownEvent, OnToolsKeyDown, RoutingStrategies.Tunnel);
        wb.Changed += Refresh; Refresh();
    }

    private void BindVector(XyvPanel panel)
    {
        if (_xyv is not null) { _xyv.HistoryChanged -= Refresh; _xyv.PropertyChanged -= OnVectorProperty; }
        _xyv = panel; panel.HistoryChanged += Refresh; panel.PropertyChanged += OnVectorProperty;
        Refresh();
    }
    private void OnVectorProperty(object? sender, Avalonia.AvaloniaPropertyChangedEventArgs e)
    { if (e.Property == Border.ChildProperty) Refresh(); }
    public MenuItem[] Create() => [_undo, _redo];

    private bool CanRun(bool redo) => !EntityEditor && (_wb.CurrentId == PageId.Tools
        ? _xyv is { IsVectorTool: true } panel && panel.CanRunHistory(redo)
        : !_wb.IsSimulating && (_wb.CurrentId switch
        {
            PageId.World => redo ? _wb.Scene.CanRedoTransform : _wb.Scene.CanUndoTransform,
            PageId.Terrain => redo ? _wb.CanRedoTerrain : _wb.CanUndoTerrain,
            _ => false
        }));
    private void Run(bool redo)
    {
        if (!CanRun(redo)) return;
        if (_wb.CurrentId == PageId.Tools) _xyv!.RunHistory(redo);
        else if (_wb.CurrentId == PageId.World)
        {
            if (redo) _wb.Scene.RedoTransform(); else _wb.Scene.UndoTransform();
            _wb.Log.Write(redo ? "已重做实体编辑" : "已撤销实体编辑");
        }
        else if (redo) _wb.RedoTerrain(); else _wb.UndoTerrain();
    }
    private void Refresh()
    {
        string suffix = _wb.CurrentId switch
        {
            PageId.World => EntityEditor ? "（请使用 XYS 工具栏）" : "实体编辑",
            PageId.Terrain => "地形", PageId.Tools => "矢量编辑", _ => ""
        };
        _undo.Header = "撤销" + suffix; _redo.Header = "重做" + suffix;
        _undo.IsEnabled = CanRun(false); _redo.IsEnabled = CanRun(true);
    }
    private void OnToolsKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || _wb.CurrentId != PageId.Tools || _xyv is not { IsVectorTool: true } ||
            e.Source is TextBox || _owner.FocusManager?.GetFocusedElement() is TextBox) return;
        RouteHistory(e);
    }
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.Source is TextBox || _wb.IsSimulating || EntityEditor || _wb.CurrentId is not (PageId.World or PageId.Terrain)) return;
        RouteHistory(e);
    }
    private void RouteHistory(KeyEventArgs e)
    {
        bool undo = e.Key == Key.Z && e.KeyModifiers == KeyModifiers.Control;
        bool redo = (e.Key == Key.Y && e.KeyModifiers == KeyModifiers.Control) ||
            (e.Key == Key.Z && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift));
        if (!undo && !redo || !CanRun(redo)) return;
        Run(redo); e.Handled = true;
    }
}