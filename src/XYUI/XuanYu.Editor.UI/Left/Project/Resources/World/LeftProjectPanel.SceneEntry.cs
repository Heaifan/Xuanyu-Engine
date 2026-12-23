namespace XuanYu.Editor.UI.Left;

internal sealed partial class LeftProjectPanel
{
    internal Func<Task> OpenSceneAsync { get; set; } = () => Task.CompletedTask;
}