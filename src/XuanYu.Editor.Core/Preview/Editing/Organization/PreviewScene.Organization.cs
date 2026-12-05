namespace XuanYu.Editor.Preview;

public sealed partial class PreviewScene
{
    public event Action? OrganizationChanged;

    public bool SetOrganizationParent(Guid child, Guid? parent)
    {
        Guid? before = World.GetOrganizationParent(child);
        if (!World.SetOrganizationParent(child, parent)) return false;
        RecordEdit(() => ReplayParent(child, before), () => ReplayParent(child, parent));
        OrganizationChanged?.Invoke();
        Publish();
        return true;
    }

    private void ReplayParent(Guid child, Guid? parent)
    {
        World.SetOrganizationParent(child, parent);
        OrganizationChanged?.Invoke();
    }
}