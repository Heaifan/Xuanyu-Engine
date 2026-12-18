using XuanYu.Core.Xyl;

namespace XuanYu.Runtime;

internal static class XyrTimeEventOperations
{
    internal static XylValue Time(XyrMechanismContext context) => XylValue.FromNumber(context.Tick);
    internal static XylValue Interval(XyrMechanismContext context) => XylValue.FromNumber(
        context.PeriodTicks ?? throw new InvalidOperationException("事件触发没有固定时间间隔。"));

    internal static void Publish(XyrMechanismContext context, XyrWorkflowEvent data, Guid? source) =>
        context.EventBus.Publish(context.Tick, source, data);

    internal static XylValue Schedule(XyrMechanismContext context, XyrWorkflowEvent data,
        Guid? source, XylValue delay) => XylValue.FromNumber(
            context.EventQueue.ScheduleAt(checked(context.Tick + ExactInteger(delay, "预约延迟")), source, data));

    internal static XylValue Cancel(XyrMechanismContext context, XylValue id) =>
        XylValue.FromBoolean(context.EventQueue.Cancel(ExactInteger(id, "预约编号")));

    private static long ExactInteger(XylValue value, string name)
    {
        double number = value.AsNumber();
        if (!double.IsFinite(number) || number < 0 || number > 9007199254740991d ||
            number != Math.Truncate(number))
            throw new ArgumentException($"{name}必须为可精确表示的非负整数。");
        return (long)number;
    }
}