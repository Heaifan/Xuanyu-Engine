using System.Globalization;
using Avalonia.Controls;
using XuanYu.Editor.UI.Right;
using XuanYu.Editor.Xyv;
using Spline = XuanYu.Editor.Xyv.XyvDocument.Spline;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private int _splineSource = -1, _splineSegment;
    private bool _retainSplineSegment;
    private Control BuildInterpolationInspector(XyvTimelineChannel channel, int key)
    {
        var group = Group("插值编辑"); var body = RightRepresentationEditor.FormBody();
        int source = channel.SourceIndex;
        var state = _playback!.GetAnimationInterpolation(source);
        if (channel.Attribute == "visibility" || channel.Interpolation == "paced" || state.Times.Count < 2)
        { group.AddControl(Hint("该通道使用固定插值，保留原生模式。")); return group; }
        string[] modes = ["linear", "discrete", "spline"];
        var mode = new ComboBox { ItemsSource = new[] { "线性", "阶跃", "贝塞尔" }, SelectedIndex = Array.IndexOf(modes, state.Mode) };
        var modeButton = new Button { Content = "应用模式" }; StyleButton(modeButton);
        modeButton.Click += (_, _) => Run(() => CommitInterpolation(source, () => _document.SetAnimationInterpolation(source, modes[mode.SelectedIndex])));
        body.Children.Add(RightRepresentationEditor.Field("通道模式", mode)); body.Children.Add(modeButton);
        int count = state.Times.Count - 1;
        if (!_retainSplineSegment || _splineSource != source) _splineSegment = Math.Clamp(key, 0, count - 1);
        _splineSource = source;
        var segment = new ComboBox { ItemsSource = Enumerable.Range(0, count).Select(i => $"{i + 1} → {i + 2}").ToArray(),
            SelectedIndex = Math.Clamp(_splineSegment, 0, count - 1) };
        body.Children.Add(RightRepresentationEditor.Field("区间", segment));
        var fields = Enumerable.Range(0, 4).Select(_ => KeyInput("0–1")).ToArray();
        string[] names = ["X1", "Y1", "X2", "Y2"];
        for (int i = 0; i < fields.Length; i++) body.Children.Add(RightRepresentationEditor.Field(names[i], fields[i]));
        var preset = new ComboBox { ItemsSource = new[] { "Linear", "Ease", "Ease In", "Ease Out", "Ease In Out" }, SelectedIndex = 0 };
        body.Children.Add(RightRepresentationEditor.Field("预设", preset));
        var applyPreset = new Button { Content = "应用预设" }; var applyValues = new Button { Content = "应用控制值" };
        foreach (var button in new[] { applyPreset, applyValues }) { StyleButton(button); body.Children.Add(button); }
        void Apply(Spline spline) => CommitInterpolation(source, () => _document.SetAnimationSpline(source, segment.SelectedIndex, spline));
        applyPreset.Click += (_, _) => Run(() => Apply(new[] { Spline.Linear, Spline.Ease, Spline.EaseIn, Spline.EaseOut, Spline.EaseInOut }[preset.SelectedIndex]));
        void ReadFields() => Apply(new(ParseSpline(fields[0]), ParseSpline(fields[1]), ParseSpline(fields[2]), ParseSpline(fields[3])));
        applyValues.Click += (_, _) => Run(ReadFields);
        foreach (var field in fields) field.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) { e.Handled = true; Run(ReadFields); } };
        void RefreshFields()
        {
            if (segment.SelectedIndex < 0) return;
            _splineSegment = segment.SelectedIndex;
            var spline = state.Mode == "spline" ? state.Splines[_splineSegment] : Spline.Linear;
            double[] values = [spline.X1, spline.Y1, spline.X2, spline.Y2];
            for (int i = 0; i < fields.Length; i++) fields[i].Text = values[i].ToString("R", CultureInfo.InvariantCulture);
            _curveView.SetSplineTarget(source, _splineSegment, state.Mode == "spline" ? spline : null);
        }
        segment.SelectionChanged += (_, _) => RefreshFields(); RefreshFields();
        body.Children.Add(Hint("预设/控制值会将整个通道切为贝塞尔。阶跃转连续时末帧对齐周期末尾。"));
        group.AddControl(body); return group;
    }

    private static double ParseSpline(TextBox field)
    {
        if (!double.TryParse(field.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
            !double.IsFinite(value) || value < 0 || value > 1) throw new InvalidDataException("控制值必须位于 [0,1]。");
        return value;
    }
    private void CommitInterpolation(int source, Func<bool> change)
    {
        if (SourceDirty) throw new InvalidDataException("请先提交或放弃源码草稿。");
        var selection = _animationTracks.Selection; double position = _animationPosition;
        _retainSplineSegment = true;
        try
        {
            _curveView.KeepView(() =>
            {
                PauseAnimation(); if (!change()) return;
                Refresh(_document.IndexOf(_layers.SelectedId)); EnterAnimation(false);
                var times = _playback!.Channels.Where(c => selection.ContainsKey(c.SourceIndex)).ToDictionary(c => c.SourceIndex,
                    c => selection[c.SourceIndex].Where(k => k < c.KeySeconds.Count).Select(k => c.KeySeconds[k]).ToArray());
                _animationTracks.Select(source, times);
                SeekAnimation(position);
            });
        }
        finally { _retainSplineSegment = false; }
    }
}