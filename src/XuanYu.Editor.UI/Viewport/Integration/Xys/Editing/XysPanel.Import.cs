using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowImport() => Run(() =>
    {
        RequireValidSource();
        var source = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinWidth = 440, Height = 180,
            Text = XysEditDocument.Blank, FontFamily = new FontFamily("Consolas") };
        var mode = new ComboBox { ItemsSource = new[] { "新建：拒绝已有 ID", "合并：保留未提及字段", "替换：完整替换指定 ID" }, SelectedIndex = 1 };
        var details = Hint("请粘贴资源包并预览变更。未列出的资源始终保留。");
        XysImportPreview? preview = null;
        source.TextChanged += (_, _) => { preview = null; details.Text = "源码已变化，请重新预览。"; };
        mode.SelectionChanged += (_, _) => { preview = null; details.Text = "导入模式已变化，请重新预览。"; };
        var inspect = Command("预览变更", () =>
        {
            try
            {
                preview = _document.PrepareImport(source.Text ?? "", (XysImportMode)mode.SelectedIndex);
                details.Text = preview.Changes.Count == 0 ? "无变化" : string.Join("\n", preview.Changes);
            }
            catch (Exception e) { preview = null; details.Text = e.Message; }
        });
        var body = new StackPanel { Spacing = 5, Children = { mode, source, inspect, details } };
        ShowForm("XYS 批量导入", body, () =>
        {
            if (preview is null) throw new InvalidOperationException("请先完成变更预览。");
            if (_document.ApplyImport(preview)) { Refresh(true); AutoSave(); }
        });
    });
}