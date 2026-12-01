using XuanYu.Core.Geodesy;
using XuanYu.World;
using XuanYu.World.Zoc;

namespace XuanYu.Editor.Pages;

public sealed class ZocViewState
{
    private readonly ZocViewParticipants _participants = new();
    private ZocViewSample[] _first = [], _second = [];
    private ZocViewSnapshot? _snapshot;
    private ZocProfile _builtProfile;
    public Guid? FirstRoot { get; private set; }
    public Guid? SecondRoot { get; private set; }
    public ZocProfile Profile { get; private set; } = new(112, 25, 2);
    public ZocViewStyle Style { get; private set; } = ZocViewStyle.Default;
    public bool Enabled { get; private set; }

    public void SetEnabled(bool value) => Enabled = value;
    public void SetRoot(WorldScene world, bool second, Guid? root)
    {
        _participants.Bind(world, second, root);
        if (second) SecondRoot = root;
        else FirstRoot = root;
    }
    public void SetStyle(ZocViewStyle style) => Style = style with
        { Opacity = Math.Clamp(style.Opacity, 0f, 1f) };
    public void SetProfile(ZocProfile profile)
    {
        if (!double.IsFinite(profile.LinkDistance) || profile.LinkDistance <= 0 ||
            !double.IsFinite(profile.Radius) || profile.Radius <= 0 ||
            !double.IsFinite(profile.CellSize) || profile.CellSize <= 0)
            throw new ArgumentException("区域参数必须是正的有限数值。");
        Profile = profile;
    }

    public ZocViewSnapshot Read(WorldScene world, GeoCoordinate? origin)
    {
        var frame = _snapshot is { } previous && previous.Frame.Origin == origin
            ? previous.Frame : new GeoZocFrame(origin);
        int excluded = 0;
        var first = _participants.Read(world, FirstRoot, frame, ref excluded);
        var second = _participants.Read(world, SecondRoot, frame, ref excluded);
        bool shared = first.Select(x => x.Id).Intersect(second.Select(x => x.Id)).Any();
        if (_snapshot is { } cached && cached.Frame == frame && cached.FirstRoot == FirstRoot &&
            cached.SecondRoot == SecondRoot && cached.ExcludedCount == excluded &&
            _builtProfile == Profile && _first.SequenceEqual(first) && _second.SequenceEqual(second))
            return cached;
        _first = first; _second = second; _builtProfile = Profile;
        // 重复参与时不裁定哪一侧拥有该实体；取消本次对照并保留槽位。
        var a = ZocBuilder.Build(shared ? [] : first.Select(x => x.Point).ToArray(), Profile);
        var b = ZocBuilder.Build(shared ? [] : second.Select(x => x.Point).ToArray(), Profile);
        return _snapshot = new(frame, FirstRoot, SecondRoot, a, b,
            ZocComparison.Compare(a.Mask, b.Mask), a.Mask.Measure(), b.Mask.Measure(), shared, excluded);
    }

    public int SelectedSlot(WorldScene world, Guid? id)
    {
        while (id is Guid current && world.Find(current) is not null)
        {
            if (id == FirstRoot) return 1;
            if (id == SecondRoot) return 2;
            id = world.GetOrganizationParent(current);
        }
        return 0;
    }


}