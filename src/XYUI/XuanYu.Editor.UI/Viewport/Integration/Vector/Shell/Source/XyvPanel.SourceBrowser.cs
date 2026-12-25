using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Threading;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly ContentControl _sourceHost = new();
    private readonly Button _sourceEditToggle = new() { Content="高亮浏览" };
    private readonly StackPanel _codeRows = new();
    private readonly ScrollViewer _codeScroll = new() { HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
        VerticalScrollBarVisibility=ScrollBarVisibility.Auto, Background=EditorTheme.InputBg };
    private IReadOnlyDictionary<Guid,int> _sourceLines = new Dictionary<Guid,int>();
    private string? _shownSource;
    private int _highlightLine=-1;
    private bool _editingSource=true;
    private const double CodeLineHeight=EditorCodeStyles.LineHeight;

    private void ToggleSourceEdit()
    {
        if(_editingSource) { PrepareSourceEdit(); SyncSource(); }
        _editingSource=!_editingSource;
        RefreshSourceEditIcon();
        _sourceHost.Content=_editingSource?_sourceEditor:_codeScroll;
        if(_editingSource) _source.Focus();
        else RefreshSourceBrowser();
        if (_animationMode && _animationTracks.SelectedChannel is { } channel) NavigateAnimationSource(channel.SourceIndex);
        else NavigateSource(_layers.SelectedIndex);
    }
    private void RefreshSourceBrowser()
    {
        if(!_sourceOpen || _editingSource || _shownSource==_committedSource) return;
        _shownSource=_committedSource; _sourceLines=XyvSourceIndex.Lines(_committedSource,_document.Tree);
        _codeRows.Children.Clear(); _highlightLine=-1;
        var lines=_committedSource.Replace("\r\n","\n").Split('\n');
        int width = EditorCodeStyles.GutterWidth(lines.Length);
        for(int i=0;i<lines.Length;i++)
        {
            int line = i + 1;
            var row = XyvCodeLine.Create(line, lines[i], CodeLineHeight, width);
            row.PointerPressed += (_, e) =>
            { if (e.GetCurrentPoint(row).Properties.IsLeftButtonPressed) Run(() => PickSourceLine(line)); };
            _codeRows.Children.Add(row);
        }
        _codeScroll.Content=_codeRows;
    }
    private void NavigateSource(int index)
    {
        if(!_sourceOpen || _committingSource || _source.IsKeyboardFocusWithin) return;
        if(index<0) { HighlightSource(-1); return; }
        var id=_layers.SelectedId;
        if(id==Guid.Empty) return;
        if(_editingSource)
        {
            if(SourceDirty) return;
            try
            {
                if(!XyvSourceIndex.Lines(_source.Text??"",_document.Tree).TryGetValue(id,out int line)) return;
                var text=_source.Text??""; int start=0;
                for(int i=1;i<line;i++) start=text.IndexOf('\n',start)+1;
                int end=text.IndexOf('\n',start); if(end<0) end=text.Length;
                _source.CaretOffset=start; _source.Select(start,end-start); _source.ScrollToLine(line);
            }
            catch(System.Xml.XmlException) { }
            return;
        }
        if(_sourceLines.TryGetValue(id,out int target)) HighlightSource(target-1);
    }
    private void HighlightSource(int index)
    {
        if(_highlightLine>=0 && _highlightLine<_codeRows.Children.Count)
            ((Border)_codeRows.Children[_highlightLine]).Background=Brushes.Transparent;
        _highlightLine=index;
        if(index<0 || index>=_codeRows.Children.Count) return;
        _sourcePosition.Text=$"行 {index+1} · 源码定位 · SVG";
        var row=(Border)_codeRows.Children[index]; row.Background=EditorTheme.AccentSoft;
        Dispatcher.UIThread.Post(()=>
        {
            if(_highlightLine!=index || !_sourceOpen || _editingSource) return;
            double y=Math.Max(0,row.Bounds.Y-_codeScroll.Viewport.Height/3);
            _codeScroll.Offset=new Vector(0,Math.Min(y,Math.Max(0,_codeScroll.Extent.Height-_codeScroll.Viewport.Height)));
        },DispatcherPriority.Loaded);
    }
}