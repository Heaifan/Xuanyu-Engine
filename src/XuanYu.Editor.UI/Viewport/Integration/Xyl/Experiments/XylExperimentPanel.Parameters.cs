using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private static readonly string[] Modes = ["模型默认", "固定值", "对象属性", "范围扫描", "自定义序列", "均匀随机", "自动匹配"];

    private Control ParameterRow(XylExperimentPair pair, XylModelParameter parameter, XylExperimentInput? input,
        XylExperimentInput effective, Action? changed = null, bool stacked = false)
    {
        var field = BuildParameterEditor(parameter, input, effective);
        var feedback = Label(""); feedback.Foreground = XylExperimentPalette.Error; feedback.IsVisible = false;
        void Commit()
        {
            try
            {
                ApplyExperimentParameter(pair, parameter, field.Read());
                feedback.IsVisible = false; changed?.Invoke();
            }
            catch (Exception error)
            {
                _status("实验：" + error.Message); _summary.Text = error.Message;
                SetOperationNotice("输入设置失败：" + error.Message, error: true);
                feedback.Text = error.Message; feedback.IsVisible = true;
            }
        }
        var apply = ButtonFor("应用输入", Commit); apply.HorizontalAlignment = HorizontalAlignment.Stretch;
        field.View.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter && e.Source is TextBox) { Commit(); e.Handled = true; }
        }, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        return new StackPanel { Spacing = 6, Children = { Label("输入参数 · " + PortName(parameter.Name, parameter.Unit)), field.View, apply, feedback } };
    }

    private void ApplyExperimentParameter(XylExperimentPair pair, XylModelParameter parameter, XylExperimentInput? source)
    {
        Edit(() =>
        {
            if (source is null) _session.ResetInput(pair, parameter.Name);
            else _session.SetInput(pair, parameter.Name, source);
        });
        SetOperationNotice("输入设置已应用：" + parameter.Name);
    }

    private (Control View, Func<XylExperimentInput?> Read) BuildParameterEditor(XylModelParameter parameter,
        XylExperimentInput? input, XylExperimentInput effective, bool compact = false)
    {
        bool boolean = parameter.DefaultValue.IsBoolean;
        int[] modes = boolean ? [0, 1, 2, 4, 6] : [0, 1, 2, 3, 4, 5, 6];
        var mode = new ComboBox { ItemsSource = modes.Select(i => Modes[i]).ToArray(),
            SelectedIndex = Array.IndexOf(modes, input is null ? 6 : ModeOf(input)), HorizontalAlignment = HorizontalAlignment.Stretch };
        EditorSelectionStyles.ApplyCombo(mode);
        var body = new StackPanel { Spacing = 6 }; var host = new ContentControl { HorizontalContentAlignment = HorizontalAlignment.Stretch };
        var type = Label("输入方式 · " + (boolean ? "boolean" : "float64") + (parameter.Unit.Length == 0 ? "" : " / " + parameter.Unit));
        if (compact)
        {
            var line = new Grid { ColumnDefinitions = new("Auto,*"), ColumnSpacing = 8 };
            Place(line, type, 0, 0); Place(line, mode, 0, 1); body.Children.Add(line);
        }
        else { body.Children.Add(type); body.Children.Add(mode); }
        body.Children.Add(host);
        var drafts = new Dictionary<int, (Control View, Func<XylExperimentInput?> Read)>();
        Func<XylExperimentInput?> read = null!;
        void Render()
        {
            int index = modes[mode.SelectedIndex];
            if (!drafts.TryGetValue(index, out var fields))
                drafts.Add(index, fields = BuildInputFields(parameter, effective, index, compact));
            host.Content = fields.View; read = fields.Read;
        }
        mode.SelectionChanged += (_, _) => Render(); Render();
        return (body, () => read());
    }
}