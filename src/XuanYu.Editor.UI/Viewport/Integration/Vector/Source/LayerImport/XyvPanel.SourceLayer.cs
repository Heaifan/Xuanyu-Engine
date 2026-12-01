using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly TextBox _layerSource = new()
    {
        AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontFamily = new FontFamily("Consolas"),
        FontSize = 12, Background = EditorTheme.PanelBg, Foreground = EditorTheme.TextMain,
        BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1), Padding = new Thickness(8,5),
        PlaceholderText = "粘贴完整 SVG 源码…", MinHeight = 0, MinWidth = 0
    };
    private readonly TextBlock _layerSourceHint = Hint("保存后成为独立图层；清空输入区不会删除图层。");

    private Control BuildSourceModes(Control documentSource)
    {
        var root = new Grid { RowDefinitions = new("Auto,*") };
        var bar = new WrapPanel { Background = EditorTheme.PanelHeaderBg };
        var document = new Button { Content = "文档源码" };
        var layer = new Button { Content = "图层源码" };
        StyleButton(document); StyleButton(layer);
        bar.Children.Add(document); bar.Children.Add(layer); Place(root, bar, 0);
        var import = BuildLayerSource();
        Place(root, documentSource, 1); Place(root, import, 1);
        void Show(bool layers)
        {
            if (layers) PrepareSourceEdit();
            documentSource.IsVisible = !layers; import.IsVisible = layers;
            TopToolRow.Paint(document, !layers); TopToolRow.Paint(layer, layers);
            if (layers) _layerSource.Focus();
        }
        document.Click += (_, _) => Run(() => Show(false));
        layer.Click += (_, _) => Run(() => Show(true));
        Show(false); return root;
    }
    private Control BuildLayerSource()
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto") };
        var actions = new WrapPanel { Background = EditorTheme.PanelHeaderBg };
        Add(actions, "保存为新图层 (Ctrl+S)", SaveSourceLayer);
        Add(actions, "清空", () => { _layerSource.Text = ""; _layerSource.Focus(); });
        Place(body, actions, 0); Place(body, _layerSource, 1); Place(body, _layerSourceHint, 2);
        ScrollViewer.SetHorizontalScrollBarVisibility(_layerSource, ScrollBarVisibility.Disabled);
        _layerSource.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key != Key.S || e.KeyModifiers != KeyModifiers.Control) return;
            e.Handled = true; Run(SaveSourceLayer);
        }, RoutingStrategies.Tunnel);
        return Frame(body);
    }
    private void SaveSourceLayer()
    {
        if (string.IsNullOrWhiteSpace(_layerSource.Text)) return;
        PrepareSourceEdit(); if (_animationMode) PauseAnimation();
        try
        {
            int index = _document.AppendSourceLayer(_layerSource.Text!);
            Refresh(index); if (_animationMode) EnterAnimation(false);
            _layerSource.Text = "";
            _layerSourceHint.Text = "已保存为新图层，可继续粘贴下一份 SVG。";
        }
        catch (Exception error) { _layerSourceHint.Text = error.Message; throw; }
    }
}