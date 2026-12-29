using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor : UserControl
{
    private readonly EditorSourceCore _expression = new(plain: true) { MinHeight = 56 };
    private readonly ContentControl _preview = new();
    private readonly TextBlock _feedback = new() { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock _editorStatus = new() { Text = "公式编辑器已就绪" };
    private readonly TextBlock _editorPosition = new();
    private readonly TextBlock _advancedSource = new() { TextWrapping = TextWrapping.Wrap, FontFamily = EditorFontStyles.Code };
    private readonly TextBlock _advancedDiagnostics = new() { TextWrapping = TextWrapping.Wrap };
    private readonly IReadOnlyDictionary<string, XylValue> _variables;
    private readonly bool? _boolean;
    private readonly bool _deferMissingValues;
    private readonly IReadOnlyList<string> _variableNames;
    private readonly Func<string, XylValue>? _evaluate;
    private readonly IReadOnlySet<string>? _modelNames;
    public EditorFormulaEditor(string expression, IReadOnlyDictionary<string, XylValue> variables, bool? boolean,
        Func<string, XylValue>? evaluate = null, IReadOnlySet<string>? modelNames = null,
        IReadOnlyList<string>? variableNames = null, bool deferMissingValues = false)
    {
        _variables = variables; _boolean = boolean; _evaluate = evaluate; _modelNames = modelNames;
        _variableNames = variableNames ?? variables.Keys.ToArray();
        _deferMissingValues = deferMissingValues;
        HorizontalAlignment = HorizontalContentAlignment = HorizontalAlignment.Stretch;
        VerticalAlignment = VerticalContentAlignment = VerticalAlignment.Stretch;
        _expression.Text = expression;
        _expression.TextArea.TextEntering += (_, e) => FormatOperatorInput(e);
        AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Source is TextBox ||
                !e.KeyModifiers.HasFlag(KeyModifiers.Control) ||
                e.KeyModifiers.HasFlag(KeyModifiers.Alt)) return;
            if (e.Key == Key.A && _expression.IsKeyboardFocusWithin)
            {
                _expression.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.Z)
            {
                if (e.KeyModifiers.HasFlag(KeyModifiers.Shift)) _expression.Redo();
                else _expression.Undo();
                e.Handled = true;
            }
            else if (e.Key == Key.Y)
            {
                _expression.Redo();
                e.Handled = true;
            }
        }, RoutingStrategies.Tunnel);
        Content = BuildEditorLayout();
        _expression.TextChanged += (_, _) => { Preview(); RefreshSuggestions(); UpdateEditorPosition(); ExpressionChanged?.Invoke(); };
        _expression.TextArea.Caret.PositionChanged += (_, _) => { RefreshSuggestions(); UpdateEditorPosition(); };
        UpdateEditorPosition();
        Preview(); RefreshSuggestions();
    }
    private void FormatOperatorInput(TextInputEventArgs e)
    {
        if (e.Text?.Length != 1) return;

        char input = e.Text[0];
        int start = _expression.SelectionLength > 0 ? _expression.SelectionStart : _expression.CaretOffset;
        int end = start + _expression.SelectionLength;
        string source = _expression.Text ?? "";
        int previous = start - 1;
        while (previous >= 0 && char.IsWhiteSpace(source[previous])) previous--;

        if (previous >= 0 && IsOperatorPair(source[previous], input))
        {
            int left = previous;
            int right = end;
            while (left > 0 && char.IsWhiteSpace(source[left - 1])) left--;
            while (right < source.Length && char.IsWhiteSpace(source[right])) right++;
            _expression.Select(left, right - left);
            e.Text = $" {source[previous]}{input} ";
            return;
        }

        if (input is '&' or '|' or '=') return;
        if (input is not ('+' or '-' or '*' or '/' or '%' or '^' or '>' or '<')) return;

        if (input is '+' or '-')
        {
            if (previous < 0 || IsPrefixOperator(source[previous])) return;
        }

        int operatorLeft = start;
        int operatorRight = end;
        while (operatorLeft > 0 && char.IsWhiteSpace(source[operatorLeft - 1])) operatorLeft--;
        while (operatorRight < source.Length && char.IsWhiteSpace(source[operatorRight])) operatorRight++;
        _expression.Select(operatorLeft, operatorRight - operatorLeft);
        e.Text = $" {input} ";
    }

    private static bool IsOperatorPair(char first, char second) =>
        (second == '=' && first is ('>' or '<' or '=' or '!')) ||
        (second == '&' && first == '&') ||
        (second == '|' && first == '|');

    private static bool IsPrefixOperator(char value) =>
        value is '(' or ',' or '+' or '-' or '*' or '/' or '%' or '^' or
            '>' or '<' or '=' or '!' or '&' or '|';

    internal event Action? ExpressionChanged;
    private void UpdateEditorPosition() => _editorPosition.Text = _expression.PositionLabel("表达式");
    public string Accept()
    {
        string source = _expression.Text ?? "";
        _ = XylMathPreview.Parse(source, _modelNames);
        // 试算失败不阻止合法公式写入草稿。
        return source;
    }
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
            return;
        }
        try
        {
            if (_deferMissingValues && AwaitRuntimeValues(source)) return;
            var result = _evaluate is null ? XylExpression.Parse(source).Evaluate(_variables) : _evaluate(source);
            if (_boolean is bool expected && result.IsBoolean != expected) throw new XylException("计算结果与输出类型不匹配。", -1);
            _feedback.Text = "试算结果：" + (result.IsBoolean ? (result.AsBoolean() ? "true" : "false") : result.AsNumber().ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            _feedback.Foreground = EditorTheme.TextMain;
        }
        catch (XylException error) { Error(error, source); }
        catch (XylModelException error) { _feedback.Text = error.Message; _feedback.Foreground = EditorTheme.Error; }
        finally { _advancedSource.Text = source; _advancedDiagnostics.Text = _feedback.Text; }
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
    private void Insert(string value, int? caret = null)
    {
        string source = _expression.Text ?? "";
        int start = _expression.SelectionLength > 0 ? _expression.SelectionStart : _expression.CaretOffset;
        int length = _expression.SelectionLength;
        string inserted = value;
        int nextOffset = caret ?? value.Length;

        if (IsFormulaOperator(value))
        {
            int previous = start - 1;
            while (previous >= 0 && char.IsWhiteSpace(source[previous])) previous--;
            bool unary = value is "!" or "+" or "-" &&
                (previous < 0 || IsPrefixOperator(source[previous]));

            if (!unary)
            {
                int left = start;
                int right = start + length;
                while (left > 0 && char.IsWhiteSpace(source[left - 1])) left--;
                while (right < source.Length && char.IsWhiteSpace(source[right])) right++;
                start = left;
                length = right - left;
                inserted = $" {value} ";
                nextOffset = inserted.Length;
            }
        }

        _expression.Document.Replace(start, length, inserted);
        int next = start + nextOffset; _expression.Focus();
        _expression.CaretOffset = next;
    }

    private static bool IsFormulaOperator(string value) =>
        value is "+" or "-" or "*" or "/" or "%" or "^" or
            ">" or ">=" or "<" or "<=" or "==" or "!=" or "&&" or "||" or "!";
}
