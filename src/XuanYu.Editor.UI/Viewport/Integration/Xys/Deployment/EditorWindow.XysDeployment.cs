using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.World.Xys;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private void DeployWorldXys()
    {
        if (_wb.CurrentId != PageId.World || _wb.IsSimulating) return;
        try
        {
            var package = _xyv.GetDeploymentPackage();
            if (package.Templates.Count == 0)
                throw new InvalidOperationException("当前 XYS 资源包没有实体模板。");
            ShowXysDeployment(package);
        }
        catch (Exception error) { _wb.Log.Error($"[XYS/世界部署] {error.Message}"); }
    }

    private void ShowXysDeployment(XysPackage package)
    {
        var templates = package.Templates.Values.OrderBy(t => t.HasComposition).ThenBy(t => t.Name).ToArray();
        var choice = new ComboBox { ItemsSource = templates.Select(t =>
            $"{(t.HasComposition ? "复合" : "基础")} · {t.Name} ({t.Id})").ToArray(),
            SelectedIndex = 0, MinWidth = 280 };
        var error = new TextBlock { Classes = { EditorFeedbackStyles.ErrorClass }, IsVisible = false,
            TextWrapping = Avalonia.Media.TextWrapping.Wrap };
        var body = new StackPanel { Spacing = 6, Children = { choice,
            new TextBlock { Text = "部署位置：当前世界视口相机目标，离地 0 m。",
                Foreground = EditorTheme.TextSub, TextWrapping = Avalonia.Media.TextWrapping.Wrap }, error } };
        CenteredEditorDialog dialog = null!;
        var confirm = EditorDialogChrome.ActionButton("部署", () =>
        {
            try
            {
                if (choice.SelectedIndex < 0) return;
                string id = templates[choice.SelectedIndex].Id;
                if (_wb.IsGeoTerrainPreview)
                {
                    if (_sharedViewport is not { } view)
                        throw new InvalidOperationException("当前视口尚未接入全球实体创建。");
                    view.DeployG07XysAtTarget(package, id);
                }
                else _wb.DeployLocalXys(package, id);
                dialog.Hide();
            }
            catch (Exception e) { error.Text = e.Message; error.IsVisible = true; _wb.Log.Error($"[XYS/世界部署] {e.Message}"); }
        });
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        dialog = new CenteredEditorDialog { Title = "部署 XYS 实体", Content = body,
            Footer = EditorDialogChrome.Actions(confirm, cancel) };
        dialog.ShowAt(this);
    }
}