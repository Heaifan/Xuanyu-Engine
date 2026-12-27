using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Editor.UI.Right;

namespace XuanYu.Editor.UI;

internal sealed partial class XyaPanel
{
    private void BuildAssetLayout()
    {
        ColumnDefinitions=new(Picking?"160,6,*,6,168":ProjectMode?"246,6,*,6,284":"200,6,*,6,220");
        RowDefinitions=new($"Auto,*,{EditorContainerStyles.StatusHeight}");
        var commands=new WrapPanel { Margin=new Thickness(EditorSpacing.Xs),Background=EditorTheme.PanelHeaderBg };
        if(!Picking) BuildManagementCommands(commands);
        Add(commands,"刷新",Reload,true); SetColumnSpan(commands,5); Children.Add(commands);
        // 主工作区此处由共享项目 Dock 接管；选择弹窗仍使用自身目录。
        PlaceAssetPanel(ProjectMode ? new Border() : AssetSection("资产目录",_folders),1,0);
        PlaceAssetPanel(AssetSection("资产列表",BuildAssetList()),1,2);
        if(ProjectMode)
        {
            ShowEmptyDetails(); PlaceAssetPanel(AssetSection("资产详情",_detailHost),1,4);
            AddAssetSplitter(1); AddAssetSplitter(3);
        }
        else PlaceAssetPanel(AssetSection("资产详情",BuildPickerDetails()),1,4);
        var statusBar=new Border { Child=_status,Background=EditorTheme.PanelHeaderBg,BorderBrush=EditorTheme.Border,
            BorderThickness=new Thickness(0,1,0,0),Padding=new Thickness(EditorSpacing.Md,0) };
        SetRow(statusBar,2); SetColumnSpan(statusBar,5); Children.Add(statusBar);
        _status.PropertyChanged+=(_,e)=>{ if(e.Property==TextBlock.TextProperty) ToolTip.SetTip(_status,_status.Text); };
    }
    private Control BuildAssetList()
    {
        var center=new Grid { RowDefinitions=new("Auto,Auto,*,Auto"),Margin=new Thickness(EditorSpacing.Sm) };
        _directoryCaption.Margin=new Thickness(EditorSpacing.Micro,EditorSpacing.Micro,EditorSpacing.Micro,EditorSpacing.Sm); _directoryCaption.TextTrimming=TextTrimming.CharacterEllipsis;
        if(ProjectMode) center.Children.Add(_directoryCaption);
        var filters=new Grid { ColumnDefinitions=new("124,*"), ColumnSpacing=EditorSpacing.Xs };
        filters.Children.Add(_motionChoice); SetColumn(_search,1); filters.Children.Add(_search);
        SetRow(filters,1); center.Children.Add(filters);
        var list=new ScrollViewer { Content=_assets,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto }; SetRow(list,2); center.Children.Add(list);
        var pages=new StackPanel { Spacing=EditorSpacing.Micro };
        pages.Children.Add(new ScrollViewer { Content=_pagination,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled });
        pages.Children.Add(_pageInfo); SetRow(pages,3); center.Children.Add(pages); return center;
    }
    private Control BuildPickerDetails()
    {
        var right=new StackPanel { Spacing=EditorSpacing.Sm,Margin=new Thickness(EditorSpacing.Md),Children={_largePreview,_selection} };
        if(!Picking)
        {
            var actions=new WrapPanel(); Add(actions,"打开编辑",()=>_open(RequireAsset())); right.Children.Add(actions);
        }
        return EditorInspectorStyles.Scroll(right);
    }
    private void AddAssetSplitter(int column)
    {
        var splitter=new GridSplitter { ResizeDirection=GridResizeDirection.Columns,ResizeBehavior=GridResizeBehavior.PreviousAndNext,
            HorizontalAlignment=HorizontalAlignment.Stretch,VerticalAlignment=VerticalAlignment.Stretch,Background=EditorTheme.Border };
        PlaceAssetPanel(splitter,1,column);
    }
}