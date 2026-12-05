namespace XuanYu.Editor.Xys;

public static class XysExternalImport
{
    public static string Combine(IReadOnlyList<string> sources)
    {
        var document = new XysEditDocument();
        foreach (string source in sources)
            document.ApplyImport(document.PrepareImport(source, XysImportMode.Create));
        return document.Source;
    }
}