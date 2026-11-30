namespace XuanYu.Editor.Xyv;

public sealed partial class XyvDocument
{
    public bool EditAnimationCurveKey(int source, int component, int key, double seconds, double value)
    {
        var track = CreatePlayback().Track(source);
        var limits = XyvCurveKeyEdit.Limits(track, component, key);
        var target = limits.Constrain(seconds, value);
        if (target == limits.Original) return false;
        var changed = XyvCurveKeyEdit.Preview(track, component, key, limits.Original, target);
        return EditKeys(source, edit =>
        {
            if (target.Seconds != limits.Original.Seconds) edit.Move([key], target.Seconds - limits.Original.Seconds);
            if (target.Value != limits.Original.Value) edit.SetValue(key, changed.Format(changed.Values[key]));
        });
    }
}