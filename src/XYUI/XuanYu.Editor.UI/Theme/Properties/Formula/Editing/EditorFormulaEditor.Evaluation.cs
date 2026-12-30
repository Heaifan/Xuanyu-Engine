using Avalonia.Controls;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private void Preview()
    {
        string source = _expression.Text ?? "";
        try { _preview.Content = EditorMathPreview.Build(XylMathPreview.Parse(source, _modelNames)); }
        catch (XylException error)
        {
            _preview.Content = new TextBlock { Text = "请检查表达式", Foreground = EditorTheme.TextSub };
            Error(error, source);
            _advancedSource.Text = source;
            _advancedDiagnostics.Text = _feedback.Text;
            RefreshCurve();
            return;
        }
        try
        {
            if (_deferMissingValues && AwaitRuntimeValues(source)) { RefreshCurve(); return; }
            var result = _evaluate is null ? XylExpression.Parse(source).Evaluate(_variables) : _evaluate(source);
            if (_boolean is bool expected && result.IsBoolean != expected)
                throw new XylException("计算结果与输出类型不匹配。", -1);
            _feedback.Text = "试算结果：" + (result.IsBoolean ? (result.AsBoolean() ? "true" : "false")
                : result.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            _feedback.Foreground = EditorTheme.TextMain;
        }
        catch (XylException error) { Error(error, source); }
        catch (XylModelException error) { _feedback.Text = error.Message; _feedback.Foreground = EditorTheme.Error; }
        finally { _advancedSource.Text = source; _advancedDiagnostics.Text = _feedback.Text; }
        RefreshCurve();
    }
    private bool AwaitRuntimeValues(string source)
    {
        var names = XylExpressionDependencies.Read(source);
        var missing = names.Where(n => !_variableNames.Contains(n, StringComparer.Ordinal) && !_variables.ContainsKey(n)).ToArray();
        if (missing.Length > 0) throw new XylException("未定义变量：" + string.Join("、", missing), -1);
        if (names.All(_variables.ContainsKey)) return false;
        _feedback.Text = "语法与变量引用检查通过；等待运行态求值。";
        _feedback.Foreground = EditorTheme.TextMain;
        return true;
    }
    private void Error(XylException error, string source)
    {
        var location = error.GetLocation(source);
        _feedback.Text = (location is null ? "" : $"位置 {error.Position + 1}：") + error.Message;
        _feedback.Foreground = EditorTheme.Error;
    }
}
