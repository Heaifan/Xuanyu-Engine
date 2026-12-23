using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void ReadLibraryDocument(string path, XyvDocument doc)
    {
        if (_sharedLibrary.Contains(path)) _sharedLibrary.OpenAsset(path,doc);
        else { using var stream=File.OpenRead(path); doc.Open(stream); }
    }
}