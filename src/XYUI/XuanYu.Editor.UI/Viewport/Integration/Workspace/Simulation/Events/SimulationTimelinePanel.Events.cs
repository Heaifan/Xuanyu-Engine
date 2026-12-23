using Avalonia.Controls;
using XuanYu.Editor.Timeline;

namespace XuanYu.Editor.UI;

internal sealed partial class SimulationTimelinePanel
{
    private readonly EditorSimulationEvents _events = new();
    private readonly Button _eventFilter = new();

    private void RefreshEvents(bool reset = false)
    {
        _view.SetEvents(_events.Visible, _events.All.Count, reset);
        _view.SetHistoryEvents(_events.VisibleHistory);
    }

    private void OpenEventFilter()
    {
        var type = new TextBox { Text = _events.TypeFilter, PlaceholderText = "事件类型（包含）", MinWidth = 260 };
        var source = new TextBox { Text = _events.SourceFilter, PlaceholderText = "来源实体 GUID（包含）" };
        var apply = new Button { Content = "应用" };
        var clear = new Button { Content = "清空" };
        EditorPrimaryButtonStyle.Apply(apply);
        var dialog = new CenteredEditorDialog { Title = "筛选预约事件", Content = new StackPanel
            { Spacing = 6, Children = { type, source, apply, clear } } };
        void Set(string t, string s)
        {
            _events.SetFilter(t, s); RefreshEvents(); RefreshCaption(); dialog.Hide();
        }
        apply.Click += (_, _) => Set(type.Text ?? "", source.Text ?? "");
        clear.Click += (_, _) => Set("", "");
        dialog.ShowAt(_eventFilter);
    }
}