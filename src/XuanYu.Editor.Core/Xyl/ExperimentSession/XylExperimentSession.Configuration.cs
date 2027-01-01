namespace XuanYu.Editor.Xyl;

public sealed partial class XylExperimentSession
{
    public void ClearResult() { Result = null; ResultState = null; }

    public void RestoreConfiguration(string source)
    {
        RestoreConfiguration(XylExperimentConfigurationJson.Deserialize(source));
    }

    public void ApplySource(string source)
    {
        var state = XylExperimentConfigurationJson.Deserialize(source);
        if (XylExperimentConfigurationJson.Serialize(state) == XylExperimentConfigurationJson.Serialize(State)) return;
        Commit(state);
    }

    public void RestoreConfiguration(XylExperimentSessionState state)
    {
        Reset();
        State = state;
    }
}