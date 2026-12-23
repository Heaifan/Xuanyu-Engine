using Avalonia.Controls;
using XuanYu.Core.Xyl;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    private void NewUnifiedModel() => ConfirmModelSwitch(() =>
    {
        var resources = ModelResources;
        var commands = _modelCommands ?? throw new InvalidOperationException("资源浏览器未接入。");
        var name = new TextBox { Text = "新建数学模型" };
        commands.ShowPrompt("新建数学模型", "确认名称即创建；初始为可计算的输入 x / 输出 x。", name, "创建",
            () => Run(() =>
            {
                if (!ReferenceEquals(_modelResources, resources)) throw new InvalidOperationException("当前项目已改变。");
                var definition = XylMathEditSession.Blank() with
                { Inputs = [new("x", XylValue.FromNumber(0))], Outputs = ["x"] };
                string path = resources.CreateXylMathModel(name.Text ?? "", definition);
                OpenSingleModel(path); commands.RefreshToolTree(path);
            }), this);
    });
}