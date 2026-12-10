using Avalonia.Controls;
using XuanYu.Editor.Preview;
using XuanYu.Editor.UI.Left;
using XuanYu.Editor.UI.Top.Persistence;
using XuanYu.Editor.UI.Top.Simulation;

namespace XuanYu.Editor.UI;

internal sealed partial class TopToolRow
{
    private Button _createCube = null!, _createUnit = null!, _worldGrid = null!, _sky = null!;
    private Button _select = null!, _translate = null!, _rotate = null!, _scale = null!, _ground = null!;
    private Button _start = null!, _stop = null!;
    private Button _openScene = null!, _saveScene = null!;
    private Button[] _projectStart = [], _projectOpen = [];

    private void BuildProject(SceneFileCommands scene)
    {
        _openScene = Add(_world, "打开场景"); _openScene.Click += async (_, _) => await scene.OpenAsync();
        _saveScene = Add(_world, "保存场景"); _saveScene.Click += async (_, _) => await scene.SaveAsync();
        Divide(_world);
    }

    internal void BindProject(LeftProjectPanel commands)
    {
        _projectStart = [ProjectButton("新建项目", "新建", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", commands.NewProjectAsync),
            ProjectButton("打开项目", "打开", "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14", commands.OpenProjectAsync)];
        _projectOpen = [ProjectButton("关闭项目", "关闭", "M2 3H14V13H2Z M5 5L11 11 M11 5L5 11", commands.CloseProjectAsync),
            ProjectButton("打开项目目录", "目录", "M1 5H6L8 7H15L12 14H1Z", commands.ShowProjectDirectoryAsync),
            ProjectButton("刷新资源", "刷新", "M13 5A6 6 0 1 0 14 10 M9 5H14V1", commands.RefreshProjectAsync),
            ProjectButton("新建文件夹", "新目录", "M1 5H6L8 7H15V14H1Z M8 8V12 M6 10H10", commands.NewFolderAsync),
            ProjectButton("新建文件", "新文件", "M3 1H10L14 5V15H3Z M8 6V12 M5 9H11", commands.NewResourceAsync),
            ProjectButton("导入文件", "导入", "M2 6V14H14V6 M8 11V1 M4 7L8 11L12 7", commands.ImportResourcesAsync),
            ProjectButton("导出原文件", "导出", "M2 6V14H14V6 M8 1V11 M4 5L8 1L12 5", commands.ExportResourcesAsync)];
        _wb.Project.Changed += RefreshProjectButtons; RefreshProjectButtons();
    }

    private Button ProjectButton(string label, string compact, string geometry, Func<Task> action)
    {
        var button = new Button(); EditorToolStyles.Configure(button, label, geometry, compact);
        button.Click += async (_, _) => await action(); _project.Children.Add(button); return button;
    }

    private void RefreshProjectButtons()
    {
        bool edit = !_wb.IsSimulating, open = _wb.Project.Current is not null;
        foreach (var button in _projectStart) button.IsVisible = edit && !open;
        foreach (var button in _projectOpen) button.IsVisible = edit && open;
    }

    private void BuildWorld(Action createCube, Action? createUnit)
    {
        _createCube = Add(_world, "创建立方体", createCube);
        _createUnit = Add(_world, "创建单位", createUnit); _createUnit.IsVisible = createUnit is not null;
        _select = Add(_world, "选择", () => _wb.SetG07TranslateMode(false));
        _translate = Add(_world, "平移", () => _wb.SetG07TranslateMode(true));
        _rotate = Add(_world, "旋转", () => _wb.SetG07GizmoMode(GeoGizmoMode.Rotate));
        _scale = Add(_world, "缩放", () => _wb.SetG07GizmoMode(GeoGizmoMode.Scale));
        _ground = Add(_world, "贴地移动", _wb.ToggleG07GroundTranslation);
        AddUnavailable(_world, "编组"); Divide(_world);
        _worldGrid = Add(_world, "网格", () => _wb.SetWorldGridEnabled(!_wb.WorldGridEnabled));
        _sky = Add(_world, "天空", () => _wb.SetSkyEnabled(!_wb.SkyEnabled)); BuildWorldZoc();
    }

    private void BuildSimulation(SimulationMenu simulation)
    {
        AddUnavailable(_simulation, "初始化");
        BuildSimulationTimeControls(simulation);
        Divide(_simulation); AddUnavailable(_simulation, "实体", "事件", "记录", "回放"); BuildSimulationZoc();
    }

    private void BuildTools() => AddUnavailable(_tools, "XYLab", "渲染", "性能", "诊断", "设置");

    private void RefreshWorkspaces()
    {
        string cubeLabel = _wb.IsGeoTerrainPreview ? "创建全球立方体（200m）" : "创建立方体";
        ToolTip.SetTip(_createCube, cubeLabel); Avalonia.Automation.AutomationProperties.SetName(_createCube, cubeLabel);
        _createCube.IsEnabled = _createUnit.IsEnabled = !_wb.IsSimulating;
        bool edit = !_wb.IsSimulating, geo = _wb.IsGeoTerrainPreview && edit;
        _select.IsEnabled = _translate.IsEnabled = _rotate.IsEnabled = _scale.IsEnabled = edit;
        _ground.IsEnabled = geo && _wb.G07TranslateMode;
        Paint(_select, edit && _wb.G07GizmoMode == GeoGizmoMode.Select);
        Paint(_translate, edit && _wb.G07TranslateMode);
        Paint(_rotate, edit && _wb.G07GizmoMode == GeoGizmoMode.Rotate);
        Paint(_scale, edit && _wb.G07GizmoMode == GeoGizmoMode.Scale);
        _openScene.IsEnabled = _saveScene.IsEnabled = edit;
        RefreshSimulationTimeControls();
        Paint(_worldGrid, _wb.WorldGridEnabled); Paint(_sky, _wb.SkyEnabled);
        RefreshProjectButtons(); RefreshZocButtons();
    }
}