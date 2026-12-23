using Avalonia.Controls;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _exportAsset = new();
    private void ShowExport() => ShowExport(false);
    private void ShowExport(bool selectionOnly) => ShowExport(selectionOnly, false);
    private void ShowExport(bool selectionOnly, bool savingNew)
    {
        var selected = _layers.SelectedIds;
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        var source = _document;
        RefreshCompositeReferences();
        var indices=selected.Select(source.IndexOf).Where(i=>i>=0).ToArray();
        XyvDocument SelectDocument(int scope) => scope switch
        { 2=>_sharedLibrary.ResolveForSave(source.ExtractAssetSelection(indices)),
            1=>_sharedLibrary.ResolveForSave(source.ExtractVisibleAsset()), _=>source };
        if(selectionOnly && indices.Length==0) throw new InvalidOperationException("请选择图层。");
        bool only=!savingNew && indices.Length>0 && (selectionOnly || !IsXysAssetPage(source));
        var doc=SelectDocument(only?2:0);
        var form = new XyvAssetExportForm(doc, _pages.Current.Name, only, _sharedLibrary,
            _symbolFolders.GetValueOrDefault(source,""), _animationMode?_animationPosition:0, indices.Length>0 && !savingNew);
        form.ScopeChanged += () =>
        {
            try { doc=SelectDocument(form.Scope); form.UpdateDocument(doc); form.Error.Text=""; }
            catch(Exception ex) { form.Error.Text=ex.Message; }
        };
        var dialog = new CenteredEditorDialog { Title=savingNew?"首次保存资产":"导出资产 / 另存为", Content=form.Body, Footer=form.Footer };
        form.Cancel.Click += (_,_)=>dialog.Hide();
        form.Confirm.Click += async (_,_)=>
        {
            try
            {
                doc=SelectDocument(form.Scope);
                if (form.External && IsXysAssetPage(source))
                    throw new InvalidOperationException("来自 XYS 的图形请导出到当前项目。");
                if (!form.External && form.Mode==VectorExportKind.CurrentFrame && doc.ReferenceIds.Count>0)
                    throw new InvalidOperationException("组合保存保留源动画；静态帧请选择外部 SVG。");
                var output = BuildExport(doc, form.Mode, form.Seconds.Text??"0",
                    form.Range, form.Padding.Text??"5", form.Custom.Text??"");
                string name = (form.Name.Text??"").Trim();
                if (name.Length==0) throw new InvalidOperationException("请输入资产名称。");
                if (form.External) { dialog.Hide(); await ExportExternalAsync(output,name); return; }
                string path = _sharedLibrary.ExportTyped(form.FolderPath,name,output);
                Guid id = _sharedLibrary.GetOrCreateId(path);
                if (form.Scope==0 && form.Mode==VectorExportKind.Original)
                {
                    _assetPages[source]=new(id,form.Range,form.Padding.Text??"5",form.Custom.Text??"",form.AssetKind,source.Svg);
                    _symbolFolders[source]=_sharedLibrary.FolderOf(path);
                }
                dialog.Hide(); _libraryKind=VectorAssetLibrary.FolderKind(_sharedLibrary.FolderOf(path)); _libraryFolder=_sharedLibrary.FolderOf(path); _libraryPage=0;
                RefreshAssetViews(); RevealGraphicAsset(path); _status.Text=$"已导出项目资产：{path}";
                CompleteXysAssetEdit(source, id);
            }
            catch (Exception ex) { form.Error.Text=ex.Message; _status.Text=$"导出失败：{ex.Message}"; }
        };
        dialog.ShowAt(_exportAsset);
    }
    private static XyvDocument BuildExport(XyvDocument doc,VectorExportKind kind,string seconds,
        VectorExportRange range,string padding,string custom)
    {
        double time=kind==VectorExportKind.CurrentFrame?ExportNumber(seconds):0;
        if(time<0 || kind==VectorExportKind.CurrentFrame && time>doc.CreatePlayback().Duration) throw new InvalidOperationException("时间超出动画范围。");
        double pad=range==VectorExportRange.Auto?ExportNumber(padding):0;
        if(pad<0 || pad>100) throw new InvalidOperationException("边距请输入0～100。");
        XyvBounds? requested=null;
        if(range==VectorExportRange.Custom)
        {
            var v=XuanYu.Render.SvgMeshReader.ReadNumbers(custom);
            if(v.Length!=4 || v[2]<=0 || v[3]<=0) throw new InvalidOperationException("需要 x y width height，宽高为正数。");
            requested=new(v[0],v[1],v[0]+v[2],v[1]+v[3]);
        }
        var scene=kind==VectorExportKind.CurrentFrame ? doc.CreatePlayback().EvaluateVisual(time) as XyvNativeScene : doc.Visual as XyvNativeScene;
        XyvBounds? bounds=scene?.Bounds is { } r?new(r.Left,r.Top,r.Right,r.Bottom):null;
        return doc.PrepareAsset(kind,time,range,bounds,requested,pad);
    }
    private static double ExportNumber(string value) => double.TryParse(value,System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture,out double result)&&double.IsFinite(result)?result:throw new FormatException("请输入有限数字。");
}