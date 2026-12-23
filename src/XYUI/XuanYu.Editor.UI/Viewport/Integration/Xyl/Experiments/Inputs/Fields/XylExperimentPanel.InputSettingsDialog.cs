using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void OpenModelInputSettings(XylExperimentModelEntry item)
    {
        if (_running is not null) throw new InvalidOperationException("请先结束或取消实验。");
        if (_commands is null) throw new InvalidOperationException("请先打开项目。");
        var objects = _session.State.Objects;
        Guid?[] ids = objects.Length == 0 ? [null] : objects.Select(o => (Guid?)o.Object.Id).ToArray();
        string[] labels = objects.Length == 0 ? ["无对象"] : objects.Select(o => o.Object.Name).ToArray();
        var targets = ids.Select((id, i) => new CheckBox { Content = labels[i], IsChecked = true }).ToArray();
        var body = new Grid { ColumnDefinitions = new("180,*,220"), ColumnSpacing = 10 };
        var select = ButtonFor("全选", () => { foreach (var c in targets) c.IsChecked = true; });
        var clear = ButtonFor("取消全选", () => { foreach (var c in targets) c.IsChecked = false; });
        var scope = new StackPanel { Spacing = 3 };
        foreach (var target in targets) scope.Children.Add(target);
        var selectionTools = new WrapPanel { Children = { select, clear } };
        var template = new ComboBox { ItemsSource = labels, HorizontalAlignment = HorizontalAlignment.Stretch,
            SelectedIndex = Math.Max(0, Array.IndexOf(ids, _inputObjects.GetValueOrDefault(item.InstanceId))) };
        EditorSelectionStyles.ApplyCombo(template);
        var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var preview = Label(""); var drafts = new Dictionary<int, ExperimentBatchDraft>();
        var summary = Label("");
        var left = new StackPanel { Spacing = 8, Children = { BatchHeading("应用对象"), selectionTools,
            new ScrollViewer { Content = scope, MaxHeight = 132, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled },
            BatchHeading("参考对象"), template, Label("参考配置用于批量草稿；切换保留草稿。"),
            BatchHeading("配置摘要"), summary, preview } };
        Place(body, BatchScroll(left), 0, 0);
        var center = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = 8 };
        Place(center, BatchHeading("参数设置 · 一次配置全部参数"), 0, 0);
        Place(center, BatchScroll(host), 1, 0); Place(body, center, 0, 1);
        Place(body, BatchScroll(BuildBatchModelPreview(item)), 0, 2);
        Guid?[] Selected() => ids.Where((_, i) => targets[i].IsChecked == true).ToArray();
        ExperimentBatchDraft Current() => drafts[template.SelectedIndex];
        void UpdatePreview()
        {
            try
            {
                summary.Text = $"已选对象：{Selected().Length} / {ids.Length}\n重复：{_session.State.Repetitions}";
                var changes = Current().Read();
                if (changes.Count == 0) { preview.Text = "请选择至少一个要应用的参数。"; return; }
                var chosen = Selected(); var plan = _session.PreviewBatchInputs(item.InstanceId, chosen, changes);
                var cases = plan.Preview.Where(p => p.ModelId == item.InstanceId && chosen.Contains(p.ObjectId)).ToArray();
                int runs = cases.Sum(p => p.PlannedRuns);
                summary.Text += $"\n预计组合：{cases.Sum(p => p.ParameterCombinations)}\n预计运行：{runs} 次";
                preview.Foreground = XylExperimentPalette.Experiment.Accent;
                preview.Text = $"整个实验预计 {plan.PlannedRuns} 次（含重复）";
            }
            catch (Exception error) { preview.Foreground = XylExperimentPalette.Error; preview.Text = error.Message; }
        }
        bool queued = false;
        void QueuePreview()
        {
            if (queued) return;
            queued = true; Dispatcher.UIThread.Post(() => { queued = false; UpdatePreview(); });
        }
        void Render()
        {
            if (!drafts.TryGetValue(template.SelectedIndex, out var draft))
                drafts.Add(template.SelectedIndex, draft = BuildBatchDraft(item, ids, template.SelectedIndex));
            host.Content = draft.View; QueuePreview();
        }
        template.SelectionChanged += (_, _) => Render();
        body.AddHandler(TextBox.TextChangedEvent, (_, _) => QueuePreview());
        body.AddHandler(SelectingItemsControl.SelectionChangedEvent, (_, _) => QueuePreview());
        body.AddHandler(Button.ClickEvent, (_, _) => QueuePreview());
        body.AddHandler(ToggleButton.IsCheckedChangedEvent, (_, _) => QueuePreview());
        Render();
        ShowBatchSettingsWindow(item.Name, body, () =>
        {
            var changes = Current().Read();
            if (changes.Count == 0) throw new InvalidOperationException("请选择至少一个要应用的参数。");
            var chosen = Selected();
            Edit(() => _session.ApplyBatchInputs(item.InstanceId, chosen, changes));
            _inputObjects[item.InstanceId] = ids[template.SelectedIndex];
            SetOperationNotice($"输入设置已应用：{chosen.Length} 个对象 / {changes.Count} 个参数");
        });
    }
}