using System.Linq.Expressions;
using XuanYu.World.Xys;

namespace XuanYu.Runtime;

public static class XyrXysFieldInstructions
{
    public static void Register(XyrWorkflowRegistry registry, XysPackage package)
        => Register(registry, package.Components);

    public static void Register(XyrWorkflowRegistry registry, IReadOnlyDictionary<string, XysComponent> components)
    {
        registry.Register(Create("xys.read", "读取实体字段", new("name", "结果变量", XyrWorkflowParameterKind.Name)
        { DefaultValue = "x", VariableTarget = true, Help = "保存读取结果的工作流变量名。" },
            args => PrepareRead(args, components)) with { XysComponents = components });
        registry.Register(Create("xys.write", "写入实体字段", new("value", "值 / 表达式", XyrWorkflowParameterKind.Expression)
        { Help = "使用工作流变量或 XYL 表达式计算要写入的值。" },
            args => PrepareWrite(args, components)) with { XysComponents = components });
    }

    public static bool IsFieldInstruction(string id) => id is "xys.read" or "xys.write";
    public static bool UsesFields(IReadOnlyList<XyrWorkflowStep> steps) => steps.Any(step =>
        IsFieldInstruction(step.InstructionId) || UsesFields(step.Then ?? []) || UsesFields(step.Else ?? []));

    private static XyrWorkflowInstruction Create(string id, string title, XyrWorkflowParameter value,
        Func<XyrWorkflowArguments, XyrPreparedWorkflowInstruction> prepare) =>
        new(id, title, "实体数据", [
            new("entity", "实体 GUID", XyrWorkflowParameterKind.Name)
                { DefaultValue = "", Help = "明确指定目标实体的非空 GUID。" },
            new("component", "组件 ID", XyrWorkflowParameterKind.Name)
                { DefaultValue = "", Help = "XYS 组件定义 ID，例如 cmp.data。" },
            new("field", "属性 ID", XyrWorkflowParameterKind.Name)
                { DefaultValue = "", Help = "XYS 属性定义 ID，例如 property.amount。" }, value],
            false, (frame, args) => prepare(args).Execute(frame, args))
        { Prepare = prepare, Description = "通过明确的 XYS 实体及字段绑定访问运行世界。" };

    private static XyrPreparedWorkflowInstruction PrepareRead(XyrWorkflowArguments args, IReadOnlyDictionary<string, XysComponent> components)
    {
        var (entity, binding) = Resolve(components, args);
        string name = args.Name("name");
        return new(
            (frame, _) => frame.SetVariable(name, frame.Context.ReadValue(entity, binding)),
            (_, context) => context.SetVariable(name,
                Expression.Call(Expression.Constant(binding), nameof(XyrXysValueBinding.Read), null,
                    context.World, Expression.Constant(entity))));
    }

    private static XyrPreparedWorkflowInstruction PrepareWrite(XyrWorkflowArguments args, IReadOnlyDictionary<string, XysComponent> components)
    {
        var (entity, binding) = Resolve(components, args);
        return new(
            (frame, runtimeArgs) => frame.Context.WriteValue(entity, binding, runtimeArgs.Evaluate("value", frame)),
            (step, context) => Expression.Call(Expression.Constant(binding), nameof(XyrXysValueBinding.Write), null,
                context.World, Expression.Constant(entity), context.Evaluate(step.Arguments["value"])));
    }

    private static (Guid Entity, XyrXysValueBinding Binding) Resolve(IReadOnlyDictionary<string, XysComponent> components, XyrWorkflowArguments args)
    {
        if (!Guid.TryParse(args.Name("entity"), out var entity) || entity == Guid.Empty)
            throw new ArgumentException("实体 GUID 无效或为空。");
        string componentId = args.Name("component"), fieldId = args.Name("field");
        if (!components.TryGetValue(componentId, out var component))
            throw new ArgumentException($"未知 XYS 组件：{componentId}");
        if (!component.Fields.ContainsKey(fieldId))
            throw new ArgumentException($"未知 XYS 属性：{componentId}/{fieldId}");
        return (entity, new XyrXysValueBinding(component, fieldId));
    }
}