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
    private readonly TextBlock _feedback = new() { TextWrapping = TextWrapping.NoWrap };
    private readonly TextBlock _editorStatus = new() { Text = "公式编辑器已就绪" };
    private readonly TextBlock _editorPosition = new();
    private readonly TextBlock _advancedSource = new() { TextWrapping = TextWrapping.Wrap, FontFamily = EditorFontStyles.Code };
    private readonly TextBlock _advancedDiagnostics = new() { TextWrapping = TextWrapping.NoWrap };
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
        _expression.TextArea.TextPasted += (_, _) => FormatPastedExpression();
        AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (TryDeleteOperator(e)) return;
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
    internal event Action? ExpressionChanged;
    private void UpdateEditorPosition() => _editorPosition.Text = _expression.PositionLabel("表达式");
    public string Accept()
    {
        string source = _expression.Text ?? "";
        _ = XylMathPreview.Parse(source, _modelNames);
        // 试算失败不阻止合法公式写入草稿。
        return source;
    }
}
