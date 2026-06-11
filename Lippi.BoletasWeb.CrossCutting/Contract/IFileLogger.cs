namespace Lippi.BoletasWeb.CrossCutting.Contract
{
    public interface IFileLogger
    {
        void LogInfo(string message);
        void LogError(string message, Exception ex = null);
        void LogWarning(string message);
        void LogDebug(string message);
    }
}
