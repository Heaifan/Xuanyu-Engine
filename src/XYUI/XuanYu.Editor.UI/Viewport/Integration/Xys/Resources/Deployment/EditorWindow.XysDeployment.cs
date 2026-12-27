using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Xya;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private void DeployWorldXys()
    {
        if (_wb.CurrentId != PageId.World || _wb.IsSimulating) return;
        try
        {
            var resources = _wb.Project.Resources ?? throw new InvalidOperationException("请先打开项目。");
            ShowXysDeployment(resources);
        }
        catch (Exception error) { _wb.Log.Error($"[XYS/世界部署] {error.Message}"); }
    }

    private void ShowXysDeployment(ProjectResources resources)
    {
        var paths = resources.EntityPackageFiles().ToArray();
        var packages = new ComboBox { MinWidth = 280, ItemsSource = paths.Select(p =>
            Path.GetRelativePath(resources.Project.RootPath, p)).ToArray() };
        var choice = new ComboBox { MinWidth = 280 };
        var error = new TextBlock { Classes = { EditorFeedbackStyles.ErrorClass }, IsVisible = false,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var body = new StackPanel { Spacing = EditorSpacing.Sm, Children = { new TextBlock { Text = "实体资源包" }, packages,
            new TextBlock { Text = "实体模板" }, choice,
            new TextBlock { Text = "使用项目中已保存的模板。部署位置：当前世界视口相机目标，离地 0 m。",
                Foreground = EditorTheme.TextSub, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, error } };
        XysPackage? package = null;
        string[] templateIds = [];
        void LoadSelection()
        {
            package = null; templateIds = []; choice.ItemsSource = Array.Empty<string>();
            error.Text = ""; error.IsVisible = false;
            if (packages.SelectedIndex < 0) { error.Text = "当前项目没有可选资源包，请先导入或保存 XYS 资源。"; error.IsVisible = true; return; }
            try
            {
                package = resources.ReadEntityPackage(paths[packages.SelectedIndex]);
                var templates = package.Templates.Values.OrderBy(t => t.HasComposition).ThenBy(t => t.Name).ToArray();
                if (templates.Length == 0) throw new InvalidOperationException("该 XYS 资源包没有实体模板。");
                templateIds = templates.Select(t => t.Id).ToArray();
                choice.ItemsSource = templates.Select(t => $"{(t.HasComposition ? "复合" : "基础")} · {t.Name} ({t.Id})").ToArray();
                choice.SelectedIndex = 0;
            }
            catch (Exception e) { package = null; error.Text = e.Message; error.IsVisible = true; }
        }
        packages.SelectionChanged += (_, _) => LoadSelection();
        int selected = Array.IndexOf(paths, _leftPanel.ProjectPanel.SelectedNode?.Path);
        if (paths.Length > 0) packages.SelectedIndex = Math.Max(0, selected);
        else LoadSelection();
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton("部署", () =>
        {
            if (package is null || choice.SelectedIndex < 0) return;
            try
            {
                DeploySelectedXys(package, templateIds[choice.SelectedIndex]);
                dialog.Hide();
            }
            catch (Exception e) { error.Text = e.Message; error.IsVisible = true; _wb.Log.Error($"[XYS/世界部署] {e.Message}"); }
        });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title = "部署 XYS 实体", Content = body,
            Footer = paths.Length == 0 ? EditorDialogChrome.Actions(cancel) : EditorDialogChrome.Actions(confirm, cancel) };
        dialog.ShowAt(this);
    }

    private void DeploySelectedXys(XysPackage package, string id)
    {
        if (_wb.IsGeoTerrainPreview)
        {
            if (_sharedViewport is not { } view)
                throw new InvalidOperationException("当前视口尚未接入全球实体创建。");
            view.DeployG07XysAtTarget(package, id);
        }
        else _wb.DeployLocalXys(package, id);
    }
}