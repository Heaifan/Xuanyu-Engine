using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _focusAnimation = new();
    private bool _animationFocusEnabled;
    private void ConfigureCurveOptions()
    {
        ConfigureTopButton(_focusAnimation, "聚焦", "M1 5 V1 H5 M11 1 H15 V5 M15 11 V15 H11 M5 15 H1 V11 M5 5 H11 V11 H5 Z");
        _focusAnimation.Click += (_, _) => { _animationFocusEnabled = !_animationFocusEnabled; ApplyLayerFocus(); };
        ConfigureCurveEditing();
        ToolTip.SetTip(_focusAnimation, "当前动画目标正常显示，其他图层保留原透明度的 25%（仅预览）");
    }
    private void ApplyAnimationFocus()
    {
        TopToolRow.Paint(_soloChannel, _animationTracks.IsChannelSolo);
        ApplyLayerFocus();
    }
}