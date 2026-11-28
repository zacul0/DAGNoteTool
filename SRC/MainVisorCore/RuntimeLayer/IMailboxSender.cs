using System;
using MainVisorCore.DefineLayer;

namespace MainVisorCore;

public interface IMailboxSender
{
    void Send(LogMessage message);
}

public static class MailboxSenderExtensions
{
    public static void Information(
        this IMailboxSender logger,
        string category,
        CoreMailboxLogLevel severity,
        string message,
        Exception? exception = null)
    {
        ArgumentNullException.ThrowIfNull(logger);
        logger.Send(new LogMessage(severity, category, message, exception));
    }
}
