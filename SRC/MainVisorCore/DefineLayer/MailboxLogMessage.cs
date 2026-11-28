using System;

namespace MainVisorCore.DefineLayer;

public enum CoreMailboxLogLevel
{
    Verbose,
    Debug,
    Information,
    Warning,
    Error,
    Fatal
}

public record LogMessage(
    CoreMailboxLogLevel Level,
    string Category,
    string Message,
    Exception? Exception = null)
{
    public static LogMessage LogInfo(string category, string message)
    {
        return new LogMessage(
            CoreMailboxLogLevel.Information,
            category,
            message
            );
    }

    public static LogMessage LogError(string category, string message, Exception? exception = null)
    {
        return new LogMessage(
            CoreMailboxLogLevel.Error,
            category,
            message,
            exception
            );
    }
}



