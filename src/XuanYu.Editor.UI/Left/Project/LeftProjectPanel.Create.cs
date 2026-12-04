using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using XuanYu.Editor.Xya;
using XuanYu.Editor.Preview.Persistence;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    private void ShowCreateProjectDialog()
    {
        var name = new TextBox { Text = "\u65B0\u9879\u76EE", MinWidth = 300 };
        var parent = new TextBox { Text = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments,
            Environment.SpecialFolderOption.DoNotVerify) };
        var library = new CheckBox { Content = "\u540C\u65F6\u5BFC\u5165\u73B0\u6709\u5F15\u64CE\u56FE\u5F62\u5E93\uFF08\u542B\u5DF2\u521B\u4F5C\u8D44\u4EA7\uFF09", IsChecked = Directory.Exists(LegacyGraphicsRoot) };
        var preview = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var browse = new Button { Content = "\u6D4F\u89C8\u2026" };
        EditorControlStyles.ApplyButton(browse);
        var pathRow = new Grid { ColumnDefinitions = new("*,8,Auto") };
        pathRow.Children.Add(parent); Grid.SetColumn(browse, 2); pathRow.Children.Add(browse);
        var content = new StackPanel { Spacing = 8, Width = 400, MaxWidth = 400,
            Children = { new TextBlock { Text = "\u9879\u76EE\u540D\u79F0" }, name,
                new TextBlock { Text = "\u9879\u76EE\u4F4D\u7F6E" }, pathRow,
                new TextBlock { Text = "\u6700\u7EC8\u9879\u76EE\u76EE\u5F55" }, new Border {
                    Padding = new Thickness(8), Background = EditorTheme.PanelHeaderBg, Child = preview },
                new TextBlock { Text = "\u5C06\u521B\u5EFA\u9ED8\u8BA4\u573A\u666F\u4E0E\u5E73\u9762\u5730\u5F62\u6587\u4EF6\u3002", FontSize = 12 }, library, error } };
        var cancel = new Button { Content = "\u53D6\u6D88" };
        var confirm = new Button { Content = "\u521B\u5EFA", IsDefault = true };
        EditorControlStyles.ApplyButton(cancel); EditorControlStyles.ApplyButton(confirm);
        var footer = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
            Children = { cancel, confirm } };
        var dialog = new CenteredEditorDialog { Title = "\u65B0\u5EFA\u9879\u76EE", Content = content, Footer = footer };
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
                var owner = TopLevel.GetTopLevel(browse) ?? throw new InvalidOperationException("\u627E\u4E0D\u5230\u9879\u76EE\u5BF9\u8BDD\u6846\u3002");
                var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title = "\u9009\u62E9\u9879\u76EE\u4F4D\u7F6E", AllowMultiple = false });
                if (folders.Count > 0) parent.Text = folders[0].TryGetLocalPath()
                    ?? throw new NotSupportedException("\u4EC5\u652F\u6301\u672C\u5730\u9879\u76EE\u76EE\u5F55\u3002");
            }
            catch (Exception e) { error.Text = e.Message; }
        };
        cancel.Click += (_, _) => dialog.Hide();
        confirm.Click += (_, _) =>
        {
            try
            {
                if (_wb.IsSimulating) throw new InvalidOperationException("\u8BF7\u5148\u505C\u6B62\u6A21\u62DF\u3002");
                string root = ProjectCreationPath.Resolve(parent.Text ?? "", name.Text ?? "");
                var project = Context.Create(root, name.Text ?? "", resources =>
                    resources.AppendStarterResources(library.IsChecked == true ? LegacyGraphicsRoot : null));
                SceneFile.Load(_wb.Scene, Path.Combine(project.RootPath, "World", ProjectResources.StarterSceneName));
                _wb.Log.Write($"[XYA/\u9879\u76EE] \u5DF2\u521B\u5EFA\uFF1A{project.RootPath}");
                dialog.Hide();
            }
            catch (Exception e)
            { error.Text = e.Message; _wb.Log.Write($"[XYA/\u9879\u76EE] \u64CD\u4F5C\u5931\u8D25\uFF1A{e.Message}"); }
        };
        RefreshPreview();
        dialog.ShowAt(this);
    }
}