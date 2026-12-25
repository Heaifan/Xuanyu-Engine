using AvaloniaEdit;
using AvaloniaEdit.Folding;
using Avalonia.Threading;

namespace XuanYu.Editor.UI;

internal sealed class EditorSourceFolding
{
    private readonly TextEditor _editor;
    private readonly FoldingManager _manager;
    private readonly bool _xml;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(300) };

    public EditorSourceFolding(TextEditor editor, bool xml)
    {
        _editor = editor; _xml = xml;
        _manager = FoldingManager.Install(editor.TextArea);
        editor.TextArea.TextView.ElementGenerators.Insert(0, new EditorFoldPlaceholder(_manager));
        var margins = editor.TextArea.LeftMargins;
        var native = margins.OfType<FoldingMargin>().Single();
        var index = margins.IndexOf(native);
        margins.RemoveAt(index);
        margins.Insert(index, new EditorFoldMargin(_manager));
        _timer.Tick += (_, _) => { _timer.Stop(); Refresh(); };
        editor.TextChanged += (_, _) => { _timer.Stop(); _timer.Start(); };
        editor.DetachedFromVisualTree += (_, _) => _timer.Stop();
        editor.AttachedToVisualTree += (_, _) => Refresh();
    }

    private void Refresh()
    {
        if (_xml)
        {
            new XmlFoldingStrategy().UpdateFoldings(_manager, _editor.Document);
            return;
        }
        var text = _editor.Text;
        var stack = new Stack<(char Token, int Offset)>();
        var folds = new List<NewFolding>();
        bool quoted = false, escaped = false;
        int error = -1;
        for (int i = 0; i < text.Length; i++)
        {
            char token = text[i];
            if (quoted)
            {
                if (escaped) escaped = false;
                else if (token == '\\') escaped = true;
                else if (token == '"') quoted = false;
                continue;
            }
            if (token == '"') { quoted = true; continue; }
            if (token is '{' or '[') { stack.Push((token, i)); continue; }
            if (token is not ('}' or ']')) continue;
            if (!stack.TryPop(out var start) || (start.Token == '{' ? token != '}' : token != ']'))
            { error = i; break; }
            if (_editor.Document.GetLineByOffset(start.Offset).LineNumber != _editor.Document.GetLineByOffset(i).LineNumber)
                folds.Add(new NewFolding(start.Offset, i + 1) { Name = start.Token == '{' ? "{…}" : "[…]" });
        }
        if (error < 0 && stack.Count > 0) error = stack.Min(x => x.Offset);
        _manager.UpdateFoldings(folds.OrderBy(x => x.StartOffset), error);
    }
}
