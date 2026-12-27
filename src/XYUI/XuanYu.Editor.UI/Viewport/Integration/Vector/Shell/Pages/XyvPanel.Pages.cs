using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private static XyvDocument NewDocument() => XyvDocument.CreateBlank(XyvNativeScene.Compile);
    private readonly Grid _pageBar = new() { ColumnDefinitions = new("*,Auto") };
    private readonly StackPanel _pageTabs = new() { Orientation=Orientation.Horizontal, Spacing=EditorSpacing.Micro };
    private readonly Button _removePage = new();

    private Control BuildPageTabs()
    {
        Place(_pageBar,new ScrollViewer { Content=_pageTabs,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled },0);
        var actions=new StackPanel { Orientation=Orientation.Horizontal, Spacing=EditorSpacing.Micro };
        actions.Children.Add(IconAction("添加页面", EditorIconPaths.Add, AddBlankPage)); Add(actions,"重命名",RenamePage);
        StyleButton(_removePage); _removePage.Content = EditorIconGlyphs.Create(EditorIconPaths.Delete, 14, EditorTheme.TextSub);
        EditorToolStyles.TrackGlyph(_removePage); ToolTip.SetTip(_removePage, "删除页面");
        Avalonia.Automation.AutomationProperties.SetName(_removePage, "删除页面"); _removePage.Click+=(_,_)=>Run(ConfirmRemovePage);
        actions.Children.Add(_removePage); Place(_pageBar,actions,0,1);
        return new Border { Background=EditorTheme.PanelHeaderBg, Child=_pageBar,
            BorderBrush=EditorTheme.Border, BorderThickness=new Thickness(0,1,0,0) };
    }
    private void RefreshPageTabs()
    {
        _pageTabs.Children.Clear();
        foreach(var page in _pages.Items)
        {
            var tab=new Button { Content=SymbolPrefix(page.Document)+page.Name }; StyleButton(tab);
            var visual=EditorNavigationLayout.DocumentTab(tab,ReferenceEquals(page,_pages.Current));
            tab.Click+=(_,_)=>Run(()=>SwitchPage(page)); _pageTabs.Children.Add(visual);
        }
        _removePage.IsEnabled=_pages.Items.Count>1;
    }
    private void SavePageSelection()
    {
        PrepareSourceEdit();
        if (_animationMode) PauseAnimation();
        _pages.Current.SelectedId=_layers.SelectedId;
    }
    private void ActivatePage()
    {
        _canvas.SetTool(XyvTool.Select);
        Refresh(_document.IndexOf(_pages.Current.SelectedId)); RefreshPageTabs();
        if (_animationMode) EnterAnimation();
        Avalonia.Threading.Dispatcher.UIThread.Post(() => _canvas.FitAll(),
            Avalonia.Threading.DispatcherPriority.Loaded);
    }
    private void SwitchPage(XyvPage page)
    {
        if(ReferenceEquals(page,_pages.Current)) return;
        SavePageSelection(); _pages.Select(page); ActivatePage();
        if (_document.ReferenceIds.Count>0) Run(RefreshCompositeReferences);
    }
    private void OpenPage(XyvDocument document,string name)
    { SavePageSelection(); _pages.Add(document,name); ActivatePage(); }
    private void AddBlankPage()
    { SavePageSelection(); _pages.Add(NewDocument()); ActivatePage(); }
    private void RenamePage()
    {
        var page=_pages.Current; var input=new TextBox { Text=page.Name, MinWidth=160 };
        CenteredEditorDialog flyout=null!;
        var save=EditorDialogChrome.ActionButton("确认",()=>Run(()=>
        { _pages.Rename(input.Text??""); flyout.Hide(); RefreshPageTabs(); }));
        var cancel=EditorDialogChrome.ActionButton("取消",()=>flyout.Hide());
        flyout=new CenteredEditorDialog { Title="重命名页面", Content=new StackPanel { Spacing=EditorSpacing.Xs, Children={Hint("请输入新的页面名称。"),input} },
            Footer=EditorDialogChrome.Actions(save,cancel) };
        flyout.ShowAt(_pageBar);
    }
    private void ConfirmRemovePage()
    {
        CenteredEditorDialog flyout=null!;
        var button=EditorDialogChrome.ActionButton("确认删除本页",()=>Run(()=>
        { SavePageSelection(); flyout.Hide(); var removed=_document;
          _pages.RemoveCurrent(); _symbolFolders.Remove(removed); ActivatePage(); }));
        var cancel=EditorDialogChrome.ActionButton("取消",()=>flyout.Hide());
        flyout=new CenteredEditorDialog { Title="删除页面", Content=Hint($"删除「{_pages.Current.Name}」？本页内容及撤销历史将移除。"),
            Footer=EditorDialogChrome.Actions(button,cancel) };
        flyout.ShowAt(_removePage);
    }
}