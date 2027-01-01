using System.Text.Json;

namespace XuanYu.Editor.UI;

internal sealed partial class XylExperimentPanel
{
    private void FormatSourceDraft()
    {
        try
        {
            using var document = JsonDocument.Parse(_sourceEditor.Text ?? "");
            _sourceEditor.Text = JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true });
            _sourceFeedback.Text = "JSON 格式已整理 · 正在校验";
            _sourceFeedback.Foreground = EditorTheme.TextSub;
        }
        catch (Exception error) { _status("JSON 格式化失败：" + error.Message); }
    }

    private void DiscardSourceDraft()
    {
        SyncSourceFromSession();
        _status("已放弃源码草稿");
    }

}
