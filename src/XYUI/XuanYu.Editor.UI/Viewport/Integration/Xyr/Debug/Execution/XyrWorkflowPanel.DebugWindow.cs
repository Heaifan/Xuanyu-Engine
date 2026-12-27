using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.Xyr;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrWorkflowPanel
{
    private sealed partial class DebugPane : UserControl
    {
        private readonly XyrWorkflowPanel _panel;
        private readonly XyrWorkflowDocument _document;
        private readonly XyrWorkflowDraft _snapshot = new();
        private readonly Guid[] _breakpoints;
        private readonly bool _debugging;
        private readonly CancellationTokenSource _stop = new();
        private TaskCompletionSource<XyrWorkflowDebugCommand>? _resume;
        private bool _finished, _populating;
        private readonly TreeView _tree = new();
        private TreeViewItem? _pausedItem;
        private readonly StackPanel _details = EditorInspectorStyles.CreateBody();
        private readonly TextBlock _heading = Hint("准备运行…");
        private readonly Button _step = new(), _continue = new(), _stopButton = new();

        internal Control Commands { get; }
        internal bool IsRunning => !_finished;
        internal bool MatchesDocument => ReferenceEquals(_document, _panel._active) &&
            ReferenceEquals(_snapshot.Steps, _document.Draft.Steps) && _document.PendingSource is null;

        internal DebugPane(XyrWorkflowPanel panel, XyrWorkflowDocument document, bool debugging)
        {
            _panel = panel; _document = document; _debugging = debugging;
            _snapshot.Load(document.Draft.Steps); _breakpoints = document.Breakpoints.ToArray();
            Commands = BuildCommands(); Content = BuildContent(); SetWaiting(false);
        }

        private Control BuildCommands()
        {
            var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = EditorSpacing.Xs };
            AddTool(actions, _continue, "继续", EditorIconPaths.Play, () => Resume(XyrWorkflowDebugCommand.Continue));
            AddTool(actions, _step, "单步", EditorIconPaths.Step, () => Resume(XyrWorkflowDebugCommand.Step));
            AddTool(actions, _stopButton, "停止", EditorIconPaths.Stop, Stop);
            AddTool(actions, new Button(), "定位", "M8 1V15 M1 8H15 M4 4H12V12H4Z", LocateSelected);
            var header = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = EditorSpacing.Md };
            header.Children.Add(actions); _heading.VerticalAlignment = VerticalAlignment.Center;
            _heading.TextWrapping = TextWrapping.NoWrap; _heading.TextTrimming = TextTrimming.CharacterEllipsis;
            _heading.Bind(ToolTip.TipProperty, new Binding(nameof(TextBlock.Text)) { Source = _heading });
            Place(header, _heading, 1); return header;
        }

        private Control BuildContent()
        {
            var columns = new Grid { ColumnDefinitions = new("3*,6,7*"), Margin = new Thickness(EditorSpacing.Xs, 0, EditorSpacing.Xs, EditorSpacing.Micro) };
            columns.ColumnDefinitions[0].MinWidth = 150; columns.ColumnDefinitions[2].MinWidth = 180;
            columns.Children.Add(EditorContainerLayout.Section("真实执行树", _tree));
            Place(columns, Split(), 1);
            Place(columns, EditorContainerLayout.Section("变量 / 输出监视", EditorInspectorStyles.Scroll(_details)), 2);
            _tree.SelectionChanged += (_, _) =>
            {
                if (SelectedTrace(_tree) is not { } entry) return;
                RefreshTraceDetails(_details, entry, _debugging);
                if (!_populating) LocateSelected();
            };
            return columns;
        }

        private static void AddTool(StackPanel host, Button button, string title, string glyph, Action action)
        {
            EditorToolStyles.Configure(button, title, glyph);
            button.Click += (_, _) => action(); host.Children.Add(button);
        }

        private void SetWaiting(bool waiting)
        {
            _step.IsVisible = _continue.IsVisible = _debugging && waiting;
            _stopButton.IsVisible = _debugging && !_finished && !_stop.IsCancellationRequested;
            if (!waiting && _pausedItem is { Tag: XyrWorkflowTraceEntry entry } item)
            { item.Header = TraceHeader(entry, _breakpoints, false); _pausedItem = null; }
        }

        private void LocateSelected()
        {
            if (!MatchesDocument || !_panel.IsCurrentDiagnostic(this)) return;
            if (SelectedTrace(_tree) is { } entry) _panel.LocateTraceStep(entry.StepId);
        }
    }
}