using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XysPanel
{
    private void EditRepresentation() => Run(() =>
    {
        RequireValidSource();
        string target = _resource;
        var representation = _document.Package.Templates[target].Representation;
        string? selected = representation is null ? null : _assetLibrary.Find(representation.Asset);
        var owner = TopLevel.GetTopLevel(this) as Window ?? throw new InvalidOperationException("找不到主窗口。");
        CenteredEditorDialog dialog = null!;
        _entityIconScenes.Clear();
        var panel = new XyaPanel(_assetLibrary, path =>
        {
            BindRepresentation(target, _assetLibrary.GetOrCreateId(path));
            dialog.Hide();
        }, RepresentationAssetTile, _ => false, (_, _) => { }, managedPicker: true)
        {
            Width = Math.Max(400, Math.Min(790, owner.ClientSize.Width * .65 - 32)),
            Height = Math.Max(200, Math.Min(460, owner.ClientSize.Height * .68 - 100))
        };
        panel.Reload();
        panel.RestorePickerSelection(selected);
        var cancel = EditorDialogChrome.ActionButton("取消", () => dialog.Hide());
        var confirm = EditorDialogChrome.ActionButton("确认选择", panel.ConfirmSelection);
        dialog = new CenteredEditorDialog { Title = "XYA · 选择表现资产", Content = panel,
            Footer = EditorDialogChrome.Actions(confirm, cancel) };
        dialog.ShowAt(this);
    });

    private Button RepresentationAssetTile(string path, Action select)
    {
        var label = new TextBlock { Text = System.IO.Path.GetFileNameWithoutExtension(path), FontSize = 11,
            TextTrimming = TextTrimming.CharacterEllipsis, TextAlignment = TextAlignment.Center };
        var preview = AssetThumbnail(_assetLibrary.GetOrCreateId(path), 80);
        var body = new StackPanel { Width = 112, Spacing = EditorSpacing.Xs, Children = { label } };
        if (preview is not null)
        {
            preview.HorizontalAlignment = HorizontalAlignment.Center;
            body.Children.Insert(0, preview);
        }
        else label.Text += "（不可预览）";
        var button = new Button { Content = body, Width = 124, Height = 126, Padding = new Thickness(EditorSpacing.Micro) };
        EditorCollectionStyles.ConfigureAssetCard(button);
        button.Click += (_, _) => select();
        ToolTip.SetTip(button, path);
        return button;
    }
}