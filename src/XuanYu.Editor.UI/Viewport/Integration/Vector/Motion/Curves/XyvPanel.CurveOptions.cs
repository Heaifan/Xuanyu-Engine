using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _focusAnimation = new();
    private bool _animationFocusEnabled;
    private void ConfigureCurveOptions()
    {
        _focusAnimation.Click += (_, _) => { _animationFocusEnabled = !_animationFocusEnabled; ApplyLayerFocus(); };
        ConfigureCurveEditing();
    }
    private void ApplyAnimationFocus()
    {
        TopToolRow.Paint(_soloChannel, _animationTracks.IsChannelSolo);
        ApplyLayerFocus();
    }
}