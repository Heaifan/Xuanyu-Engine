using Avalonia.Controls;
using Avalonia.Media;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private readonly EditorSourceCore _sourceEditor = new();
    private readonly TextBlock _sourceFeedback = new()
    {
        FontSize = EditorFontStyles.Caption,
        FontFamily = EditorFontStyles.Ui
    };
    private readonly TextBlock _sourcePosition = new()
    {
        FontSize = EditorFontStyles.Caption,
        FontFamily = EditorFontStyles.Ui
    };

    private Control BuildSourceEditor()
    {
        _sourceEditor.Text = XylExperimentConfigurationJson.Serialize(_session.State);
        _sourceFeedback.Text = "实验配置 · 源码视图";
        return _sourceEditor.BuildView(_sourceFeedback, _sourcePosition, _status);
    }
}
