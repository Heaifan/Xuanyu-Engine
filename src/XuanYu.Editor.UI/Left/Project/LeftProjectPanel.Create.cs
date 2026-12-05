using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private void ShowCreateProjectDialog()
    {
        var name = new TextBox { Text = "新项目", MinWidth = 300 };
        var parent = new TextBox { Text = ProjectCreationPath.DefaultParent(Environment.CurrentDirectory) };
        var library = new CheckBox { Content = "同时导入现有引擎图形库（含已创作资产）", IsChecked = Directory.Exists(LegacyGraphicsRoot) };
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var browse = new Button { Content = "浏览…" };
        EditorControlStyles.ApplyButton(browse);
        var pathRow = new Grid { ColumnDefinitions = new("*,8,Auto") };
        pathRow.Children.Add(parent); Grid.SetColumn(browse, 2); pathRow.Children.Add(browse);
        var content = new StackPanel { Spacing = 8, Width = 400, MaxWidth = 400,
            Children = { new TextBlock { Text = "项目名称" }, name,
                new TextBlock { Text = "项目位置" }, pathRow,
                new TextBlock { Text = "最终项目目录" }, new Border {
                    Padding = new Thickness(8), Background = EditorTheme.PanelHeaderBg, Child = preview },
                new TextBlock { Text = "将创建默认场景与平面地形文件。", FontSize = 12 }, library, error } };
        var cancel = new Button { Content = "取消" };
        var confirm = new Button { Content = "创建", IsDefault = true };
        EditorControlStyles.ApplyButton(cancel); EditorControlStyles.ApplyButton(confirm);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            Children = { cancel, confirm } };
        var dialog = new CenteredEditorDialog { Title = "新建项目", Content = content, Footer = footer };
        void RefreshPreview()
        {
            try { preview.Text = ProjectCreationPath.Resolve(parent.Text ?? "", name.Text ?? ""); }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException)
            { preview.Text = e.Message; }
            error.Text = "";
        }
        name.TextChanged += (_, _) => RefreshPreview();
        parent.TextChanged += (_, _) => RefreshPreview();
        browse.Click += async (_, _) =>
        {
            try
            {
                var owner = TopLevel.GetTopLevel(browse) ?? throw new InvalidOperationException("找不到项目对话框。");
                var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = "选择项目位置", AllowMultiple = false });
                if (folders.Count > 0) parent.Text = folders[0].TryGetLocalPath()
                    ?? throw new NotSupportedException("仅支持本地项目目录。");
            }
            catch (Exception e) { error.Text = e.Message; }
        };
        cancel.Click += (_, _) => dialog.Hide();
        confirm.Click += (_, _) =>
        {
            try
            {
                if (_wb.IsSimulating) throw new InvalidOperationException("请先停止模拟。");
                string root = ProjectCreationPath.Resolve(parent.Text ?? "", name.Text ?? "");
                var project = _wb.CreateProject(root, name.Text ?? "", resources =>
                    resources.AppendStarterResources(library.IsChecked == true ? LegacyGraphicsRoot : null));
                _wb.Log.Write($"[XYA/项目] 已创建：{project.RootPath}");
                dialog.Hide();
            }
            catch (Exception e)
            { error.Text = e.Message; _wb.Log.Write($"[XYA/项目] 操作失败：{e.Message}"); }
        };
        RefreshPreview();
        dialog.ShowAt(this);
    }
}