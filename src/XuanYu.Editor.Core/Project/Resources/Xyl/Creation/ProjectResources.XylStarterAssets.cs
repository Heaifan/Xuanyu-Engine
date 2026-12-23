using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.Xya;

public sealed partial class ProjectResources
{
    public string CreateXylStarterAsset(string parent, string name, ProjectResourceKind kind) => kind switch
    {
        ProjectResourceKind.XylObject => CreateXylObject(name, new(Guid.NewGuid(), name, []), parent),
        ProjectResourceKind.XylModel => CreateXylMathModel(name,
            XylMathEditSession.Blank() with { Formulas = [new("y", "0")], Outputs = ["y"] }, parent),
        ProjectResourceKind.XylExperiment => CreateXylExperiment(name,
            new(new XylExperimentSession().State, XylExperimentLayout.Default), parent),
        _ => throw new ArgumentException("请选择 XYL 专业资产类型。", nameof(kind))
    };
}