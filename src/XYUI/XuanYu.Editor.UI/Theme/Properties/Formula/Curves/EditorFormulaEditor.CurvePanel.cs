using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private readonly ComboBox _curveVariable = new() { MinWidth = 76 };
    private readonly TextBox _curveMinimum = new() { Text = "-5", Width = 54 };
    private readonly TextBox _curveMaximum = new() { Text = "5", Width = 54 };
    private readonly ContentControl _curveView = new();
    private readonly TextBlock _curveStatus = new() { Foreground = EditorTheme.TextSub, FontSize = EditorFontStyles.Caption };
    private bool _updatingCurveSelection;
    private bool _curvePreviewEnabled;
    private string? _curveSelectedName;

    private Control BuildCurvePanel()
    {
        var settings = new Grid { ColumnDefinitions = new("Auto,*,Auto,54,Auto,54"), ColumnSpacing = EditorSpacing.Xs };
        EditorPropertyChoices.Place(settings, SectionLabel("变量"), 0);
        EditorPropertyChoices.Place(settings, _curveVariable, 1);
        EditorPropertyChoices.Place(settings, SectionLabel("范围"), 2);
        EditorPropertyChoices.Place(settings, _curveMinimum, 3);
        EditorPropertyChoices.Place(settings, SectionLabel("至"), 4);
        EditorPropertyChoices.Place(settings, _curveMaximum, 5);
        var body = new Grid { RowDefinitions = new("Auto,*,Auto"), RowSpacing = EditorSpacing.Xs, MinHeight = 0 };
        EditorPropertyChoices.Place(body, settings, 0);
        _curveView.HorizontalAlignment = HorizontalAlignment.Stretch;
        _curveView.VerticalAlignment = VerticalAlignment.Stretch;
        EditorPropertyChoices.Place(body, _curveView, 0, 1);
        EditorPropertyChoices.Place(body, _curveStatus, 0, 2);
        _curveVariable.SelectionChanged += (_, _) => { if (!_updatingCurveSelection) RefreshCurve(); };
        _curveMinimum.TextChanged += (_, _) => RefreshCurve();
        _curveMaximum.TextChanged += (_, _) => RefreshCurve();
        return PanelFrame(body);
    }

    private void RefreshCurve()
    {
        if (!_curvePreviewEnabled) return;
        string source = _expression.Text ?? "";
        try
        {
            var names = XylExpressionDependencies.Read(source)
                .Where(name => _variables.ContainsKey(name) || _variableNames.Contains(name, StringComparer.Ordinal))
                .ToArray();
            string? selected = _curveVariable.SelectedItem as string;
            _updatingCurveSelection = true;
            _curveVariable.ItemsSource = names;
            _curveVariable.SelectedItem = selected is not null && names.Contains(selected, StringComparer.Ordinal)
                ? selected : names.FirstOrDefault();
            _updatingCurveSelection = false;
            if (_curveVariable.SelectedItem is not string variable)
            {
                _curveView.Content = null;
                _curveStatus.Text = "表达式中没有可扫描的数值变量。";
                return;
            }
            if (_curveSelectedName != variable)
            {
                _curveSelectedName = variable;
                _curveMinimum.Text = variable is "p" ? "0.001" : variable is "k" or "n" ? "0" : "-5";
                _curveMaximum.Text = variable is "p" ? "0.999" : variable is "k" or "n" ? "20" : "5";
            }
            if (!double.TryParse(_curveMinimum.Text, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double minimum) ||
                !double.TryParse(_curveMaximum.Text, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out double maximum) ||
                !double.IsFinite(minimum) || !double.IsFinite(maximum) || minimum >= maximum)
            {
                _curveView.Content = null;
                _curveStatus.Text = "请输入有效的递增范围。";
                return;
            }
            if (_modelNames is not null && XylExpressionDependencies.ReadCalls(source).Any(_modelNames.Contains))
            {
                _curveView.Content = null;
                _curveStatus.Text = "当前公式包含模型函数，暂不支持独立曲线扫描。";
                return;
            }
            var samples = XylCurveSampler.Sample(XylExpression.Parse(source), _variables,
                variable, minimum, maximum, 256);
            _curveView.Content = XylFormulaCurveView.ForExpression(samples);
            int valid = samples.Count(sample => sample.Y.HasValue);
            _curveStatus.Text = $"{valid}/{samples.Count} 个有效采样点";
        }
        catch (XylException error)
        {
            _curveView.Content = null;
            _curveStatus.Text = error.Message;
        }
        finally { _updatingCurveSelection = false; }
    }
}
