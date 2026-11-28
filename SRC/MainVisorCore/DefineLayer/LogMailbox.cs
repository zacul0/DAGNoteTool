using System;
using System.Threading.Channels;
using System.Threading.Tasks;
using MainVisorCore;
using Serilog;
using Serilog.Events;

namespace MainVisorCore.DefineLayer;

public sealed class LogMailbox : IMailboxSender
{
    private readonly Channel<LogMessage> _channel =
        Channel.CreateUnbounded<LogMessage>();

    public void Send(LogMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!_channel.Writer.TryWrite(message))
        {
            throw new InvalidOperationException("The log mailbox is no longer accepting messages.");
        }
    }

    public async Task ReceiveAsync()
    {
        await foreach (var message in _channel.Reader.ReadAllAsync().ConfigureAwait(false))
        {
            Log.Write(
                ToSerilogLevel(message.Level),
                message.Exception,
                "[{Category}] {Message}",
                message.Category,
                message.Message);
        }
    }

    public void Complete() => _channel.Writer.TryComplete();

    private static LogEventLevel ToSerilogLevel(CoreMailboxLogLevel level) => level switch
    {
        CoreMailboxLogLevel.Verbose => LogEventLevel.Verbose,
        CoreMailboxLogLevel.Debug => LogEventLevel.Debug,
        CoreMailboxLogLevel.Information => LogEventLevel.Information,
        CoreMailboxLogLevel.Warning => LogEventLevel.Warning,
        CoreMailboxLogLevel.Error => LogEventLevel.Error,
        CoreMailboxLogLevel.Fatal => LogEventLevel.Fatal,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown mailbox log level.")
    };
}
