using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using XuanYu.Runtime;

namespace XuanYu.Editor.UI.Top.Simulation;

internal sealed partial class SimulationMenu
{
    private async Task OpenRandomSeedAsync()
    {
        bool running = _wb.IsSimulating;
        ulong? seed = running ? _wb.Simulation.Random.Seed : _wb.SimulationSeed;
        var dialog = new Window { Title = running ? "本次模拟随机种子" : "项目随机种子",
            Width = 440, SizeToContent = SizeToContent.Height, CanResize = false,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var input = new TextBox { Text = seed?.ToString(CultureInfo.InvariantCulture) ?? "",
            PlaceholderText = "留空使用自动种子", IsReadOnly = running };
        var hint = new TextBlock { Text = running ? "本次运行的实际种子，可选中文本复制。停止后可设为固定种子。" :
            "留空：每次开始自动生成。填写整数：每次开始使用相同种子。",
            TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = EditorTheme.TextSub };
        var close = new Button { Content = running ? "关闭" : "取消" };
        EditorControlStyles.ApplyButton(close);
        close.Click += (_, _) => dialog.Close();
        var commands = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            HorizontalAlignment = HorizontalAlignment.Right, Children = { close } };
        var content = new StackPanel { Margin = new Thickness(16), Spacing = 10,
            Children = { hint, new TextBlock { Text = "Seed（UInt64）" }, input } };
        if (!running)
        {
            var generate = new Button { Content = "生成固定种子" };
            var automatic = new Button { Content = "自动" };
            var save = new Button { Content = "保存" };
            foreach (var button in new[] { generate, automatic, save }) EditorControlStyles.ApplyButton(button);
            generate.Click += (_, _) => input.Text = XyrRandomService.GenerateSeed().ToString(CultureInfo.InvariantCulture);
            automatic.Click += (_, _) => input.Text = "";
            save.Click += (_, _) => SaveRandomSeed(dialog, input, status);
            var tools = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
                Children = { automatic, generate } };
            content.Children.Add(tools);
            content.Children.Add(status);
            commands.Children.Add(save);
        }
        content.Children.Add(commands);
        dialog.Content = EditorDialogChrome.Frame(dialog, content);
        await dialog.ShowDialog(_owner);
    }

    private void SaveRandomSeed(Window dialog, TextBox input, TextBlock status)
    {
        string text = (input.Text ?? "").Trim();
        ulong? seed = null;
        if (text.Length != 0)
        {
            if (!ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out ulong value))
            {
                status.Text = "请输入 0 至 18446744073709551615 的整数，或留空。";
                return;
            }
            seed = value;
        }
        try { _wb.SetSimulationSeed(seed); }
        catch (Exception error)
        {
            status.Text = $"保存失败：{error.Message}";
            _wb.Log.Error($"[XYR/随机] {status.Text}", "XYR");
            return;
        }
        dialog.Close();
    }
}