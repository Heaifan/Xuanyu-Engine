using XuanYu.Runtime;

namespace XuanYu.Editor.Xyr;

public sealed partial class XyrWorkflowDraft
{
    private static (XyrWorkflowStep Step, XyrWorkflowSlot Slot)? Locate(
        IReadOnlyList<XyrWorkflowStep> steps, XyrWorkflowSlot block, Guid id)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            if (step.Id == id) return (step, block with { Index = i });
            var nested = Locate(step.Then ?? [], new(step.Id, false, 0), id)
                ?? Locate(step.Else ?? [], new(step.Id, true, 0), id);
            if (nested is not null) return nested;
        }
        return null;
    }

    private static bool Contains(XyrWorkflowStep step, Guid id) => step.Id == id ||
        Locate(step.Then ?? [], new(step.Id, false, 0), id) is not null ||
        Locate(step.Else ?? [], new(step.Id, true, 0), id) is not null;

    private static IReadOnlyList<XyrWorkflowStep> GetBlock(IReadOnlyList<XyrWorkflowStep> root, XyrWorkflowSlot slot)
    {
        var block = root;
        if (slot.Owner is Guid owner)
        {
            var found = Locate(root, XyrWorkflowSlot.Root(0), owner)
                ?? throw new ArgumentException("目标分支不存在。");
            block = (slot.Otherwise ? found.Step.Else : found.Step.Then)
                ?? throw new ArgumentException("该指令没有此分支。");
        }
        if (slot.Index < 0 || slot.Index > block.Count) throw new ArgumentOutOfRangeException(nameof(slot));
        return block;
    }

    private static IReadOnlyList<XyrWorkflowStep> InsertInto(IReadOnlyList<XyrWorkflowStep> root,
        XyrWorkflowSlot slot, XyrWorkflowStep step)
    {
        var list = GetBlock(root, slot).ToList(); list.Insert(slot.Index, step);
        return SetBlock(root, slot, list.AsReadOnly());
    }

    private static IReadOnlyList<XyrWorkflowStep> RemoveFrom(IReadOnlyList<XyrWorkflowStep> root, XyrWorkflowSlot slot)
    {
        var list = GetBlock(root, slot).ToList(); list.RemoveAt(slot.Index);
        return SetBlock(root, slot, list.AsReadOnly());
    }

    private static IReadOnlyList<XyrWorkflowStep> SetBlock(IReadOnlyList<XyrWorkflowStep> root,
        XyrWorkflowSlot slot, IReadOnlyList<XyrWorkflowStep> list) => slot.Owner is Guid owner
        ? Replace(root, owner, s => slot.Otherwise ? s with { Else = list } : s with { Then = list }) : list;

    private static IReadOnlyList<XyrWorkflowStep> Replace(IReadOnlyList<XyrWorkflowStep> steps,
        Guid id, Func<XyrWorkflowStep, XyrWorkflowStep> update) => Array.AsReadOnly(steps.Select(s =>
        s.Id == id ? update(s) : s with { Then = s.Then is null ? null : Replace(s.Then, id, update),
            Else = s.Else is null ? null : Replace(s.Else, id, update) }).ToArray());

    private static XyrWorkflowStep Clone(XyrWorkflowStep step) => step with
    {
        Id = Guid.NewGuid(),
        Then = step.Then is null ? null : Array.AsReadOnly(step.Then.Select(Clone).ToArray()),
        Else = step.Else is null ? null : Array.AsReadOnly(step.Else.Select(Clone).ToArray())
    };
}