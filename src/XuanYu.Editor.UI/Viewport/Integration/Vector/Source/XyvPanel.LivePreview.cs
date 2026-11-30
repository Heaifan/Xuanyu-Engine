using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly DispatcherTimer _sourceTimer = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private string? _sourceError;
    private bool _committingSource;

    private void WireSourcePreview()
    {
        _sourceTimer.Tick += (_, _) => Run(RefreshSourcePreview);
        WireAnimationSourceSelection();
        _source.PropertyChanged += (_, e) =>
        { if (e.Property == Avalonia.Controls.TextBox.CaretIndexProperty) UpdateSourcePosition(); };
        _source.TextChanged += (_, _) =>
        {
            UpdateSourcePosition(); _sourceTimer.Stop(); _sourceError=null;
            if(SourceDirty) { if (_animationMode) PauseAnimation(); _sourceTimer.Start(); }
            UpdateSourceState();
        };
        _source.AddHandler(KeyDownEvent, (_,e)=>
        {
            if(e.Key==Key.S && e.KeyModifiers==KeyModifiers.Control)
            { ApplySource(); e.Handled=true; return; }
            // 未提交的源码草稿仍由文本框处理局部撤销；已提交内容使用文档历史。
            if (!SourceDirty && (e.KeyModifiers == KeyModifiers.Control && (e.Key is Key.Z or Key.Y) ||
                e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift) && e.Key == Key.Z))
            { e.Handled = true; RunHistory(e.Key == Key.Y || e.KeyModifiers.HasFlag(KeyModifiers.Shift)); }
        },RoutingStrategies.Tunnel);
    }

    private void RefreshSourcePreview()
    {
        _sourceTimer.Stop();
        if(!SourceDirty) return;
        string text=_source.Text??"";
        XyvDocument preview;
        try
        {
            if(string.IsNullOrWhiteSpace(text)) throw new InvalidDataException("请输入完整 SVG；清空页面请使用图层删除或新建。");
            preview=_document.CreateSourcePreview(text);
        }
        catch(Exception error)
        { _sourceError=error.Message; UpdateSourceState(); return; }
        CommitSourcePreview(preview, text);
    }

    private void PrepareEdit()
    {
        if(_animationMode) throw new InvalidOperationException("请先切换至矢量编辑模式。");
        PrepareSourceEdit();
    }
    private void PrepareSourceEdit()
    {
        if(!SourceDirty) return;
        RefreshSourcePreview();
        if(SourceDirty) throw new InvalidOperationException("请先修复或放弃无效的 SVG 源码草稿。");
    }

    private void DiscardSource()
    {
        Refresh(-1); if (_animationMode) EnterAnimation(false);
        _status.Text="XYV · 已放弃无效或未提交源码";
    }
}