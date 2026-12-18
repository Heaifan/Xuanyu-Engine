namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void ClearResult() { Result = null; ResultState = null; }

    public void RestoreConfiguration(string source)
    {
        RestoreConfiguration(XylExperimentConfigurationJson.Deserialize(source));
    }

    public void RestoreConfiguration(XylExperimentSessionState state)
    {
        Reset();
        State = state;
    }
}