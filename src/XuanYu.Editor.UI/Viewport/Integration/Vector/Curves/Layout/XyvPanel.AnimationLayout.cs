using Avalonia.Controls;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private readonly Button _curveMaxButton = new();
    private double _timelineTop = 2d / 3, _curveTop = .5;
    private bool _curveMaximized;

    private void ConfigureCurveMaxButton()
    {
        SetTransportIcon(_curveMaxButton, "M1 5 V1 H5 M11 1 H15 V5 M15 11 V15 H11 M5 15 H1 V11", "最大化曲线区域 / 恢复");
        _curveMaxButton.Click += (_, _) =>
        {
            if (_curveMaximized) RestoreAnimationLayout();
            else
            {
                RememberAnimationLayout(); _curveMaximized = true;
                _body.Children[0].IsVisible = _timelineSplit.IsVisible = false;
                _body.RowDefinitions[0].Height = new GridLength(0);
                _body.RowDefinitions[1].Height = new GridLength(0);
                _body.RowDefinitions[2].Height = new GridLength(1, GridUnitType.Star);
                TopToolRow.Paint(_curveMaxButton, true);
            }
        };
    }
    private void RememberAnimationLayout()
    {
        if (_curveMaximized) return;
        double top = _body.RowDefinitions[0].ActualHeight, bottom = _body.RowDefinitions[2].ActualHeight;
        if (top <= 0 || bottom <= 0) return;
        if (_curveMode) _curveTop = top / (top + bottom); else _timelineTop = top / (top + bottom);
    }
    private void RestoreAnimationLayout()
    {
        _curveMaximized = false;
        _body.Children[0].IsVisible = true;
        _timelineSplit.IsVisible = _animationMode;
        double top = !_animationMode ? 1 : _curveMode ? _curveTop : _timelineTop;
        _body.RowDefinitions[0].Height = new GridLength(top, GridUnitType.Star);
        _body.RowDefinitions[1].Height = new GridLength(_animationMode ? 6 : 0);
        _body.RowDefinitions[2].Height = _animationMode ? new GridLength(1 - top, GridUnitType.Star) : new GridLength(0);
        TopToolRow.Paint(_curveMaxButton, false);
    }
}