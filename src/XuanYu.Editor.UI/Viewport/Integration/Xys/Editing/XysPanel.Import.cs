using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using System.Text.Json;
using XuanYu.Editor.Xys;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void ShowImport() => ShowImport(XysEditDocument.Blank);

    internal void ShowImport(string initialSource) => Run(() =>
    {
        RequireValidSource();
        var source = new TextBox { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
            Text = initialSource };
        var mode = new ComboBox { ItemsSource = new[] { "新建：拒绝已有 ID", "合并：保留未提及字段", "替换：完整替换指定 ID" }, SelectedIndex = 1 };
        var feedback = Hint("");
        var summary = Hint("");
        var details = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        var browse = new Button { Content = "浏览 JSON…" };
        EditorControlStyles.ApplyButton(browse);
        var top = new Grid { ColumnDefinitions = new("*,Auto"), ColumnSpacing = 6 };
        top.Children.Add(mode); Grid.SetColumn(browse, 1); top.Children.Add(browse);
        var editor = EditorCodeStyles.Wrap(source, feedback, summary);
        editor.Height = 240; editor.MinWidth = 440;
        var body = new StackPanel { Spacing = 6, Children = { top, editor, feedback, summary,
            new ScrollViewer { Content = details, MaxHeight = 100 } } };
        XysImportPreview? preview = null;
        void RefreshPreview()
        {
            try
            {
                preview = _document.PrepareImport(source.Text ?? "", (XysImportMode)mode.SelectedIndex);
                feedback.Foreground = EditorTheme.TextSub;
                feedback.Text = "JSON 校验通过，可以导入";
                summary.Text = ImportSummary(preview);
                details.Text = preview.Changes.Count == 0 ? "无变化" : string.Join("\n", preview.Changes);
            }
            catch (Exception e)
            {
                preview = null; feedback.Foreground = EditorTheme.Error;
                feedback.Text = "JSON 无效：" + e.Message;
                summary.Text = ""; details.Text = "";
            }
        }
        source.PropertyChanged += (_, e) => { if (e.Property == TextBox.TextProperty) RefreshPreview(); };
        mode.SelectionChanged += (_, _) => RefreshPreview();
        browse.Click += async (_, _) =>
        {
            try
            {
                var owner = TopLevel.GetTopLevel(source) ?? throw new InvalidOperationException("找不到导入对话框。");
                var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
                { Title = "选择外部 XYS JSON", AllowMultiple = false,
                    FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }] });
                if (files.Count == 0) return;
                using var stream = await files[0].OpenReadAsync();
                using var reader = new StreamReader(stream);
                string text = await reader.ReadToEndAsync();
                if (source.Text == text) RefreshPreview(); else source.Text = text;
            }
            catch (Exception e)
            {
                preview = null; feedback.Foreground = EditorTheme.Error;
                feedback.Text = "读取 JSON 失败：" + e.Message;
                summary.Text = ""; details.Text = "";
            }
        };
        RefreshPreview();
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton("确认导入", () =>
        {
            try
            {
                RequireValidSource();
                if (preview is null) return;
                if (_document.ApplyImport(preview)) { Refresh(true); AutoSave(); }
                dialog.Hide();
            }
            catch (Exception e) { feedback.Foreground = EditorTheme.Error; feedback.Text = e.Message; }
        });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title = "XYS 批量导入", Content = body,
            Footer = EditorDialogChrome.Actions(confirm, cancel) };
        dialog.ShowAt(this);
    });

    private static string ImportSummary(XysImportPreview preview)
    {
        using var document = JsonDocument.Parse(preview.ResultSource);
        var root = document.RootElement;
        return $"导入后：值类型 {root.GetProperty("types").GetArrayLength()} · 属性 {root.GetProperty("properties").GetArrayLength()} · " +
            $"组件 {root.GetProperty("components").GetArrayLength()} · 模板 {root.GetProperty("templates").GetArrayLength()}";
    }
}