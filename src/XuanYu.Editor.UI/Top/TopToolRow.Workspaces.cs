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
        _openScene = Add(_world, "\u6253\u5f00\u573a\u666f"); _openScene.Click += async (_, _) => await scene.OpenAsync();
        _saveScene = Add(_world, "\u4fdd\u5b58\u573a\u666f"); _saveScene.Click += async (_, _) => await scene.SaveAsync();
        Divide(_world);
    }

    internal void BindProject(LeftProjectPanel commands)
    {
        _projectStart = [ProjectButton("\u65b0\u5efa\u9879\u76ee", "\u65b0\u5efa", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", commands.NewProjectAsync),
            ProjectButton("\u6253\u5f00\u9879\u76ee", "\u6253\u5f00", "M1 5H6L8 7H15L12 14H1Z M1 5V2H7L9 5H14", commands.OpenProjectAsync)];
        _projectOpen = [ProjectButton("\u5173\u95ed\u9879\u76ee", "\u5173\u95ed", "M2 3H14V13H2Z M5 5L11 11 M11 5L5 11", commands.CloseProjectAsync),
            ProjectButton("\u6253\u5f00\u9879\u76ee\u76ee\u5f55", "\u76ee\u5f55", "M1 5H6L8 7H15L12 14H1Z", commands.ShowProjectDirectoryAsync),
            ProjectButton("\u5237\u65b0\u8d44\u6e90", "\u5237\u65b0", "M13 5A6 6 0 1 0 14 10 M9 5H14V1", commands.RefreshProjectAsync),
            ProjectButton("\u65b0\u5efa\u6587\u4ef6\u5939", "\u65b0\u76ee\u5f55", "M2 4H6L8 6H14V14H2Z M8 8V12 M6 10H10", commands.NewFolderAsync),
            ProjectButton("\u65b0\u5efa\u6587\u4ef6", "\u65b0\u6587\u4ef6", "M3 1H10L14 5V15H3Z M8 6V12 M5 9H11", commands.NewResourceAsync),
            ProjectButton("\u5bfc\u5165\u6587\u4ef6", "\u5bfc\u5165", "M2 6V14H14V6 M8 11V1 M4 7L8 11L12 7", commands.ImportResourcesAsync),
            ProjectButton("\u5bfc\u51fa\u539f\u6587\u4ef6", "\u5bfc\u51fa", "M2 6V14H14V6 M8 1V11 M4 5L8 1L12 5", commands.ExportResourcesAsync)];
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
        _createCube = Add(_world, "\u521b\u5efa\u7acb\u65b9\u4f53", createCube);
        _createUnit = Add(_world, "\u521b\u5efa\u5355\u4f4d", createUnit); _createUnit.IsVisible = createUnit is not null;
        _select = Add(_world, "\u9009\u62e9", () => _wb.SetG07TranslateMode(false));
        _translate = Add(_world, "\u5e73\u79fb", () => _wb.SetG07TranslateMode(true));
        _rotate = Add(_world, "\u65cb\u8f6c", () => _wb.SetG07GizmoMode(GeoGizmoMode.Rotate));
        _scale = Add(_world, "\u7f29\u653e", () => _wb.SetG07GizmoMode(GeoGizmoMode.Scale));
        _ground = Add(_world, "\u8d34\u5730\u79fb\u52a8", _wb.ToggleG07GroundTranslation);
        AddUnavailable(_world, "\u7f16\u7ec4"); Divide(_world);
        _worldGrid = Add(_world, "\u7f51\u683c", () => _wb.SetWorldGridEnabled(!_wb.WorldGridEnabled));
        _sky = Add(_world, "\u5929\u7a7a", () => _wb.SetSkyEnabled(!_wb.SkyEnabled)); BuildWorldZoc();
    }

    private void BuildSimulation(SimulationMenu simulation)
    {
        AddUnavailable(_simulation, "\u521d\u59cb\u5316");
        _start = Add(_simulation, "\u5f00\u59cb", simulation.Start); _stop = Add(_simulation, "\u505c\u6b62", simulation.Stop);
        Divide(_simulation); AddUnavailable(_simulation, "\u5b9e\u4f53", "\u4e8b\u4ef6", "\u8bb0\u5f55", "\u56de\u653e"); BuildSimulationZoc();
    }

    private void BuildTools() => AddUnavailable(_tools, "XYLab", "\u6e32\u67d3", "\u6027\u80fd", "\u8bca\u65ad", "\u8bbe\u7f6e");

    private void RefreshWorkspaces()
    {
        string cubeLabel = _wb.IsGeoTerrainPreview ? "\u521b\u5efa\u5168\u7403\u7acb\u65b9\u4f53\uff08200m\uff09" : "\u521b\u5efa\u7acb\u65b9\u4f53";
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
        _start.IsEnabled = edit; _stop.IsEnabled = _wb.IsSimulating;
        Paint(_worldGrid, _wb.WorldGridEnabled); Paint(_sky, _wb.SkyEnabled);
        RefreshProjectButtons(); RefreshZocButtons();
    }
}