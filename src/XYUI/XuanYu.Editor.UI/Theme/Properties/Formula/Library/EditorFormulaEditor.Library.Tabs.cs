using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Core.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class EditorFormulaEditor
{
    private Control BuildLibrary()
    {
        var functionPane = BuildFunctionLibrary();
        var variablePane = BuildVariables();
        var functionTab = EditorPropertyChoices.Button("函数库", "显示函数库", () => { });
        var variableTab = EditorPropertyChoices.Button("变量库", "显示变量库", () => { });
        functionTab.Click += (_, _) =>
        {
            functionPane.IsVisible = true;
            variablePane.IsVisible = false;
            PaintLibraryTabs(functionTab, variableTab, true);
        };
        variableTab.Click += (_, _) =>
        {
            functionPane.IsVisible = false;
            variablePane.IsVisible = true;
            PaintLibraryTabs(functionTab, variableTab, false);
        };
        functionTab.HorizontalContentAlignment = HorizontalAlignment.Center;
        variableTab.HorizontalContentAlignment = HorizontalAlignment.Center;
        functionTab.HorizontalAlignment = variableTab.HorizontalAlignment = HorizontalAlignment.Stretch;
        functionTab.Height = variableTab.Height = 30;
        var tabs = new Grid { ColumnDefinitions = new("*,*"), ColumnSpacing = EditorSpacing.Xs };
        EditorPropertyChoices.Place(tabs, functionTab, 0);
        EditorPropertyChoices.Place(tabs, variableTab, 1);

        var content = new Grid { MinHeight = 0 };
        content.Children.Add(functionPane);
        content.Children.Add(variablePane);
        variablePane.IsVisible = false;
        PaintLibraryTabs(functionTab, variableTab, true);

        var root = new Grid { RowDefinitions = new("Auto,*"), RowSpacing = EditorSpacing.Sm, MinHeight = 0 };
        EditorPropertyChoices.Place(root, tabs, 0);
        EditorPropertyChoices.Place(root, content, 0, 1);
        return root;
    }

    private void PaintLibraryTabs(Button functionTab, Button variableTab, bool functions)
    {
        functionTab.Background = functions ? EditorButtonPalette.Selected : EditorTheme.PanelBg;
        functionTab.Foreground = functions ? EditorButtonPalette.SelectedForeground : EditorTheme.TextMain;
        functionTab.BorderBrush = functions ? EditorButtonPalette.SelectedForeground : EditorTheme.Border;
        variableTab.Background = functions ? EditorTheme.PanelBg : EditorButtonPalette.Selected;
        variableTab.Foreground = functions ? EditorTheme.TextMain : EditorButtonPalette.SelectedForeground;
        variableTab.BorderBrush = functions ? EditorTheme.Border : EditorButtonPalette.SelectedForeground;
        functionTab.FontWeight = functions ? FontWeight.SemiBold : FontWeight.Normal;
        variableTab.FontWeight = functions ? FontWeight.Normal : FontWeight.SemiBold;
    }
}
