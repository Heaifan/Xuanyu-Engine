using Avalonia.Controls;
using XuanYu.Editor.Xyl;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void NewExperiment() => ConfirmExperimentSwitch(() =>
    {
        var commands = _commands ?? throw new InvalidOperationException("请先打开项目。");
        var resources = _resources ?? throw new InvalidOperationException("请先打开项目。");
        var name = new TextBox { Text = "新实验" };
        commands.ShowPrompt("新建实验", "确认名称即创建一个实验资产。", name, "创建", () => Run(() =>
        {
            RequireExperimentIdle();
            if (!ReferenceEquals(_resources, resources)) throw new InvalidOperationException("当前项目已改变。");
            var initial = new XylExperimentAsset(new XylExperimentSession().State, XylExperimentLayout.Default);
            string path = resources.CreateXylExperiment(name.Text ?? "", initial);
            var (id, asset) = resources.OpenXylExperiment(path);
            LoadExperimentAsset(id, asset, path); FinishExperimentSave(path);
        }), this);
    });

}