using NLog;
using System;

namespace RadialLauncher.Services
{
    public static class LoggerService
    {
        private static readonly Logger _logger = LogManager.GetCurrentClassLogger();

        public static void Info(string message)
        {
            _logger.Info(message);
        }

        public static void Warn(string message)
        {
            _logger.Warn(message);
        }

        public static void Error(string message)
        {
            _logger.Error(message);
        }

        public static void Error(Exception ex, string message = "")
        {
            _logger.Error(ex, message);
        }

        public static void Fatal(Exception ex, string message = "")
        {
            _logger.Fatal(ex, message);
        }

        public static void ShutDown()
        {
            Environment.Exit(0);
        }
    }
}
