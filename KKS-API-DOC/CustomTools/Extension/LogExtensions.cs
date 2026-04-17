namespace KKS_API_DOC.Extension;

public static class LogExtensions
{
    public static void LogInfo(this object obj, object data) => MiunaKKAPI.Logger.LogInfo(data);
    public static void LogWarn(this object obj, object data) => MiunaKKAPI.Logger.LogWarning(data);
    public static void LogErr(this object obj, object data) => MiunaKKAPI.Logger.LogError(data);
}