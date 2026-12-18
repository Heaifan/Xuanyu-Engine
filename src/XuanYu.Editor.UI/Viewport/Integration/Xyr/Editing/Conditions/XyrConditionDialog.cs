using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyr;

namespace XuanYu.Editor.UI;

internal sealed partial class XyrConditionDialog : Window
{
    private static readonly string[] Operators = [">", "<", "==", "!=", ">=", "<="];
    private readonly TextBox _left = new(), _right = new(), _expression = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    private readonly ComboBox _relation = new() { ItemsSource = new[] { "大于  >", "小于  <", "等于  ==", "不等于  !=", "大于等于  >=", "小于等于  <=" }, SelectedIndex = 0 };
    private readonly Button _visual = new() { Content = "可视化条件", Width = 112 }, _free = new() { Content = "自由表达式", Width = 98 };
    private readonly ContentControl _host = new() { HorizontalContentAlignment = HorizontalAlignment.Stretch };
    private readonly TextBlock _preview = new() { TextTrimming = TextTrimming.CharacterEllipsis, FontSize = 14, FontWeight = FontWeight.SemiBold },
        _error = new() { FontSize = 11, Foreground = EditorTheme.Error, TextWrapping = TextWrapping.Wrap };
    private readonly Control _visualFields, _freeFields;
    private bool _visualMode;
    private readonly IReadOnlyList<string> _variables;

    internal XyrConditionDialog(string source, int line, IReadOnlyList<string>? variables = null)
    {
        _variables = variables ?? [];
        Title = $"编辑条件 · {line:D2}"; Width = 620; Height = 330; CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner; Background = EditorTheme.PanelBg;
        _expression.Text = source; Content = BuildContent();
        _visualFields = BuildVisualFields(); _freeFields = BuildFreeFields();
        _left.TextChanged += (_, _) => UpdatePreview(); _right.TextChanged += (_, _) => UpdatePreview();
        _expression.TextChanged += (_, _) => UpdatePreview(); _relation.SelectionChanged += (_, _) => UpdatePreview();
        _visual.Click += (_, _) => ChangeMode(true); _free.Click += (_, _) => ChangeMode(false);
        KeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; Close(null); } };
        ChangeMode((source.Trim() is "true" or "false") || XyrConditionText.TrySplit(source, out _, out _, out _));
    }

    private string Current => !_visualMode ? _expression.Text ?? "" : HasOperands
        ? XyrConditionText.Compose(_left.Text ?? "", Operators[_relation.SelectedIndex], _right.Text ?? "") : "";
    private bool HasOperands => !string.IsNullOrWhiteSpace(_left.Text) && !string.IsNullOrWhiteSpace(_right.Text);

    private void ChangeMode(bool visual)
    {
        if (_host.Content is not null && visual == _visualMode) return;
        string source = Current;
        _host.Content = null;
        _visualMode = visual;
        if (visual)
        {
            bool split = XyrConditionText.TrySplit(source, out var left, out var op, out var right);
            if (!split && source.Trim() is ("true" or "false"))
            { left = source.Trim(); op = "=="; right = "true"; split = true; }
            _left.Text = split ? left : ""; _right.Text = split ? right : "";
            _relation.SelectedIndex = split ? Array.IndexOf(Operators, op) : 0;
            _host.Content = _visualFields;
        }
        else
        {
            if (!string.IsNullOrWhiteSpace(source)) _expression.Text = source;
            _host.Content = _freeFields;
        }
        EditorToolStyles.Paint(_visual, visual); EditorToolStyles.Paint(_free, !visual);
        UpdatePreview();
        if (visual && !HasOperands) _error.Text = "当前表达式无法直接拆分，请填写新条件；切回自由表达式可恢复原内容。";
    }

    private void UpdatePreview()
    {
        _preview.Text = Current; ToolTip.SetTip(_preview, Current); _error.Text = "";
    }

    private void Confirm()
    {
        string result = Current;
        if (string.IsNullOrWhiteSpace(result)) { _error.Text = "请填写完整的条件表达式。"; return; }
        try { _ = XylExpression.Parse(result); Close(result); }
        catch (XylException error) { _error.Text = error.Message; }
    }
}