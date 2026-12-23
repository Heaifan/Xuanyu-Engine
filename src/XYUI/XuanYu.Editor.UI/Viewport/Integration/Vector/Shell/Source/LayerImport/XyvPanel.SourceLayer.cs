using static XuanYu.Editor.UI.Top.Shortcuts.ShortcutInput;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using SvgPath = Avalonia.Controls.Shapes.Path;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly TextBox _layerSource = new()
    {
        AcceptsReturn = true, TextWrapping = TextWrapping.Wrap,
        BorderBrush = EditorTheme.Border, BorderThickness = new Thickness(1),
        PlaceholderText = "粘贴完整 SVG 源码…", MinHeight = 0, MinWidth = 0
    };
    private readonly TextBlock _layerSourceHint = Hint("保存后成为独立图层；清空输入区不会删除图层。");

    private Control BuildSourceModes()
    {
        var root = new Grid { RowDefinitions = new("Auto,*") };
        var bar = new WrapPanel { Background = EditorTheme.PanelHeaderBg };
        var document = new Button { Content = "文档源码" };
        var layer = new Button { Content = "图层源码" };
        StyleButton(document); StyleButton(layer);
        var documentCommands = new WrapPanel();
        var documentSource = BuildSourceArea(documentCommands);
        bar.Children.Add(document); bar.Children.Add(layer);
        bar.Children.Add(documentCommands); Place(root, bar, 0);
        var import = BuildLayerSource();
        Place(root, documentSource, 1); Place(root, import, 1);
        void Show(bool layers)
        {
            if (layers) PrepareSourceEdit();
            documentSource.IsVisible = documentCommands.IsVisible = !layers;
            import.IsVisible = layers;
            TopToolRow.Paint(document, !layers); TopToolRow.Paint(layer, layers);
            if (layers) _layerSource.Focus();
        }
        document.Click += (_, _) => Run(() => Show(false));
        layer.Click += (_, _) => Run(() => Show(true));
        Show(false); return root;
    }
    private const string SaveSourceGlyph = "M2 2H12L14 4V14H2Z M5 2V6H11V2 M5 14V9H11V14";

    private void RefreshSourceEditIcon() => SourceIcon(_sourceEditToggle,
        _editingSource ? "M1 8 Q8 0 15 8 Q8 16 1 8 Z M8 5 A3 3 0 1 0 8 11 A3 3 0 1 0 8 5 Z"
            : "M2 13L3 9L11 1L15 5L7 13Z M2 15H14",
        _editingSource ? "高亮浏览" : "编辑源码");

    private static void SourceIcon(Button button, string glyph, string tip)
    {
        EditorToolStyles.ApplyButton(button);
        button.Width = button.MinWidth = 28;
        button.Height = 28; button.Padding = new Thickness(0);
        button.Content = new SvgPath { Data = StreamGeometry.Parse(glyph), Width = 14, Height = 14,
            Stretch = Stretch.Uniform, Stroke = EditorTheme.TextMain, StrokeThickness = 1.25,
            Fill = Brushes.Transparent, IsHitTestVisible = false };
        ToolTip.SetTip(button, tip);
        Avalonia.Automation.AutomationProperties.SetName(button, tip);
    }

    private Control BuildLayerSource()
    {
        var body = new Grid { RowDefinitions = new("Auto,*,Auto") };
        var actions = new WrapPanel { Background = EditorTheme.PanelHeaderBg };
        Add(actions, "保存为新图层 (Ctrl+S)", SaveSourceLayer);
        Add(actions, "清空", () => { _layerSource.Text = ""; _layerSource.Focus(); });
        Place(body, actions, 0); Place(body, EditorCodeStyles.Wrap(_layerSource, _layerSourceHint), 1); Place(body, _layerSourceHint, 2);
        _layerSource.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (!IsSaveShortcut(e)) return;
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