using System;
using System.Text;
using BepInEx.Logging;

namespace GameMod.Toolkit
{
    internal sealed class StructuredLog
    {
        private readonly ManualLogSource _logger;

        public StructuredLog(ManualLogSource logger)
        {
            _logger = logger;
        }

        public void Info(string area, string hook, string message, params (string Key, string Value)[] fields)
        {
            _logger.LogInfo(Format(area, hook, message, fields));
        }

        public void Warn(string area, string hook, string message, params (string Key, string Value)[] fields)
        {
            _logger.LogWarning(Format(area, hook, message, fields));
        }

        public void Error(string area, string hook, string message, params (string Key, string Value)[] fields)
        {
            _logger.LogError(Format(area, hook, message, fields));
        }

        private static string Format(string area, string hook, string message, params (string Key, string Value)[] fields)
        {
            var builder = new StringBuilder();
            builder.Append("[MCA11Y][");
            builder.Append(area);
            builder.Append("][");
            builder.Append(hook);
            builder.Append("] ");
            builder.Append(message);

            if (fields == null || fields.Length == 0)
            {
                return builder.ToString();
            }

            foreach (var field in fields)
            {
                builder.Append(" | ");
                builder.Append(field.Key);
                builder.Append("=");
                builder.Append(field.Value ?? string.Empty);
            }

            return builder.ToString();
        }
    }
}
