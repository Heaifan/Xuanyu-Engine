namespace XuanYu.Editor.UI;

internal sealed partial class XylPanel
{
    internal void SaveCurrentAsset()
    {
        if (_experimentObjectCopy is { } objectCopy) { objectCopy.SaveCurrentAsset(); return; }
        if (_experimentModelCopy is { } modelCopy) { modelCopy.SaveCurrentAsset(); return; }
        if (_mode == 0) _objectPanel.SaveCurrentAsset();
        else if (_mode == 2) Experiment.SaveExperiment();
        else if (_mathActive) _mathPanel.SaveCurrentAsset();
        else if (_compositeActive) _compositePanel.SaveCurrentAsset();
        else Run(() => SaveModel());
    }

    internal void SaveBoundAssets(List<string> issues, Action<string, Action> attempt)
    {
        if (GuardExperimentCopy()) { issues.Add("XYL：请先应用或取消实验副本。"); return; }
        attempt("XYL 对象", () => _objectPanel.SaveBoundAssets(issues, attempt));
        attempt("XYL 模型", () =>
        {
            if (_mathActive) _mathPanel.SaveBoundAsset(issues);
            else if (_compositeActive) _compositePanel.SaveBoundAsset(issues);
            else if (HasPendingModelEdits)
            {
                if (_modelSession.AssetId is null) issues.Add("XYL 旧版模型尚未绑定资产。");
                else SaveModel();
            }
        });
        attempt("XYL 实验", () => Experiment.SaveBoundAsset(issues));
    }
}