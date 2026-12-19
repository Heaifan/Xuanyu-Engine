using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftWorkspacePanel
{
    private Grid _runtimeTabs = null!;
    private Grid _runtimeBody = null!;
    private readonly Button _resourceTab = new() { Content = "资源浏览器" };
    private readonly Button _entityTab = new() { Content = "运行态实体" };

    private void BuildRuntimeTabs()
    {
        _runtimeTabs = new Grid { RowDefinitions = new("Auto,*") };
        var header = new Grid { ColumnDefinitions = new("*,*"), Margin = new Thickness(4, 3), ColumnSpacing = 4 };
        TopToolRow.StyleButton(_resourceTab);
        TopToolRow.StyleButton(_entityTab);
        _resourceTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        _entityTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        _resourceTab.Click += (_, _) => SelectRuntimeTab(false);
        _entityTab.Click += (_, _) => SelectRuntimeTab(true);
        Grid.SetColumn(_entityTab, 1);
        header.Children.Add(_resourceTab); header.Children.Add(_entityTab);
        _runtimeBody = new Grid();
        Grid.SetRow(_runtimeBody, 1);
        _runtimeTabs.Children.Add(header); _runtimeTabs.Children.Add(_runtimeBody);
    }

    private void AttachRuntimeTabs()
    {
        Grid.SetRow(_dock, 0); Grid.SetRow(_professional, 0);
        _runtimeBody.Children.Add(_dock); _runtimeBody.Children.Add(_professional);
        SelectRuntimeTab(false);
    }

    private void SelectRuntimeTab(bool entities)
    {
        _dock.IsVisible = !entities;
        _professional.IsVisible = entities;
        TopToolRow.Paint(_resourceTab, !entities);
        TopToolRow.Paint(_entityTab, entities);
    }

    private void ReleaseRuntimeTabs()
    {
        _runtimeBody.Children.Clear();
        _dock.IsVisible = true;
        _professional.IsVisible = true;
    }
}