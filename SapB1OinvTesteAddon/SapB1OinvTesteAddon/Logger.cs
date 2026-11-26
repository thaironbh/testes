using System;
using System.IO;
using System.Text;

namespace SapB1OinvTesteAddon
{
    internal static class Logger
    {
        private static readonly object SyncLock = new object();
        private static readonly string LogDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SapB1OinvTesteAddon");
        private static readonly string LogFilePath = Path.Combine(LogDirectory, "addon.log");

        public static string FilePath => LogFilePath;
        public static void Info(string message) => Write("INFO", message);
        public static void Warn(string message) => Write("WARN", message);
        public static void Error(string message, Exception ex = null) =>
            Write("ERROR", ex == null ? message : message + Environment.NewLine + ex);

        private static void Write(string level, string message)
        {
            try
            {
                lock (SyncLock)
                {
                    if (!Directory.Exists(LogDirectory)) Directory.CreateDirectory(LogDirectory);
                    File.AppendAllText(
                        LogFilePath,
                        string.Format("{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2}{3}", DateTime.Now, level, message, Environment.NewLine),
                        Encoding.UTF8);
                }
            }
            catch { }
        }
    }
}