using Lippi.BoletasWeb.CrossCutting.Contract;
using System;
using System.IO;

namespace Lippi.BoletasWeb.CrossCutting.Implement
{
    public class FileLogger : IFileLogger
    {
        private readonly string _logDirectory;
        private readonly object _lock = new object();

        public FileLogger()
        {
            _logDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            if (!Directory.Exists(_logDirectory))
            {
                Directory.CreateDirectory(_logDirectory);
            }
        }

        public void LogInfo(string message)
        {
            WriteLog("INFO", message);
        }

        public void LogError(string message, Exception ex = null)
        {
            var fullMessage = ex != null ? $"{message} - Exception: {ex}" : message;
            WriteLog("ERROR", fullMessage);
        }

        public void LogWarning(string message)
        {
            WriteLog("WARNING", message);
        }

        public void LogDebug(string message)
        {
            WriteLog("DEBUG", message);
        }

        private void WriteLog(string level, string message)
        {
            try
            {
                var fileName = $"BoletasWeb_{DateTime.Now:yyyyMMdd}.log";
                var filePath = Path.Combine(_logDirectory, fileName);
                var logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff} [{level}] {message}{Environment.NewLine}";

                lock (_lock)
                {
                    File.AppendAllText(filePath, logEntry);
                }
            }
            catch
            {
                // No lanzar excepciones para no caer el servicio
            }
        }
    }
}
