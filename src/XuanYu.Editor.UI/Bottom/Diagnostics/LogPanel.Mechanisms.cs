using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI;

public sealed partial class LogPanel
{
    private Grid? _debugWorkspace;
    private Grid _debugHeader = null!;
    private StackPanel _launchTools = null!;
    private readonly ContentControl _debugContent = new()
    {
        HorizontalContentAlignment = HorizontalAlignment.Stretch,
        VerticalContentAlignment = VerticalAlignment.Stretch
    };
    private readonly ContentControl _diagnosticToolbar = new()
    { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly Button _mechanismTab = new() { Content = "机制调试" },
        _probeTab = new() { Content = "运行探针" };
    private Control? _mechanismContent, _mechanismToolbar;
    private Action? _runMechanism, _debugMechanism, _fastMechanism;
    private bool _mechanismWorkspace, _mechanismSelected, _mechanismPresented;
    internal event Action? MechanismDiagnosticsOpened;

    private Control DebugWorkspace()
    {
        if (_debugWorkspace is not null) return _debugWorkspace;
        _debugHeader = new Grid { ColumnDefinitions = new("Auto,Auto,*"), ColumnSpacing = 6, Margin = new Thickness(4, 2) };
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        foreach (var button in new[] { _mechanismTab, _probeTab })
        {
            EditorToolStyles.ApplyButton(button); button.Width = double.NaN;
            button.Padding = new Thickness(6, 0); tabs.Children.Add(button);
        }
        _mechanismTab.Click += (_, _) => SelectDebugMode(true);
        _probeTab.Click += (_, _) => SelectDebugMode(false);
        _launchTools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3 };
        var run = new Button(); EditorToolStyles.Configure(run, "试运行", "M4 2L14 8L4 14Z");
        var fast = new Button(); EditorToolStyles.Configure(fast, "高速运行", "M9 1L3 9H8L7 15L13 7H8Z");
        ToolTip.SetTip(fast, "无逐指令追踪；使用编译执行器，非内置积木使用解释器。");
        var debug = new Button(); EditorToolStyles.Configure(debug, "调试", "M5 3H11V13H5Z M2 6H5 M11 6H14 M2 10H5 M11 10H14 M8 1V3");
        run.Click += (_, _) => _runMechanism?.Invoke(); debug.Click += (_, _) => _debugMechanism?.Invoke();
        fast.Click += (_, _) => _fastMechanism?.Invoke();
        _launchTools.Children.Add(run); _launchTools.Children.Add(fast); _launchTools.Children.Add(debug);
        _debugHeader.Children.Add(tabs); Grid.SetColumn(_launchTools, 1); _debugHeader.Children.Add(_launchTools);
        Grid.SetColumn(_diagnosticToolbar, 2); _debugHeader.Children.Add(_diagnosticToolbar);
        var root = _debugWorkspace = new Grid { RowDefinitions = new("Auto,*") };
        root.Children.Add(_debugHeader); Grid.SetRow(_debugContent, 1); root.Children.Add(_debugContent);
        SelectDebugMode(_mechanismSelected);
        return root;
    }

    internal void BindMechanismCommands(Action run, Action debug, Action fast)
    { _runMechanism = run; _debugMechanism = debug; _fastMechanism = fast; }

    internal void SetMechanismWorkspace(bool active)
    {
        _mechanismWorkspace = active;
        if (!active)
        {
            _mechanismContent = _mechanismToolbar = null; _mechanismPresented = false;
            _runMechanism = _debugMechanism = _fastMechanism = null;
        }
        _mechanismSelected = active;
        if (_debugWorkspace is not null) SelectDebugMode(active);
        if (active) SelectTab("调试");
    }

    internal void SetMechanismContent(Control? content, Control? toolbar = null)
    {
        _mechanismContent = content; _mechanismToolbar = toolbar;
        if (_debugWorkspace is not null && _mechanismSelected) SelectDebugMode(true);
    }

    internal void ShowMechanismDiagnostics(Control content, Control toolbar)
    {
        SetMechanismContent(content, toolbar); _mechanismSelected = true;
        DebugWorkspace(); SelectDebugMode(true);
        SetFolded(false); SelectTab("调试");
        if (_mechanismPresented) return;
        _mechanismPresented = true; MechanismDiagnosticsOpened?.Invoke();
    }

    private void SelectDebugMode(bool mechanism)
    {
        _mechanismSelected = mechanism && _mechanismWorkspace;
        _debugHeader.IsVisible = _mechanismWorkspace;
        _launchTools.IsVisible = _diagnosticToolbar.IsVisible = _mechanismSelected;
        EditorToolStyles.Paint(_mechanismTab, _mechanismSelected);
        EditorToolStyles.Paint(_probeTab, !_mechanismSelected);
        _diagnosticToolbar.Content = _mechanismSelected ? _mechanismToolbar : null;
        _debugContent.Content = _mechanismSelected
            ? _mechanismContent ?? EditorInspectorStyles.Empty("点击试运行、高速运行或调试。")
            : _debugView;
    }
}