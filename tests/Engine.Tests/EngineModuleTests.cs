using System;
using System.Collections.Generic;
using Engine;
using MainVisorCore;
using MainVisorCore.DefineLayer;
using MainVisorCore.RuntimeLayer;
using Xunit;

namespace Engine.Tests;

public sealed class EngineModuleTests(Xunit.Abstractions.ITestOutputHelper xunitOutput)
{
    [Fact]
    public void Start_ForwardsEnqueuedUiEventToTestOutputHelper()
    {
        var outputHelper = new RecordingTestOutputHelper(xunitOutput);
        var module = new EngineModule();

        module.Start(new TestMailboxSender(outputHelper), new TestOutputQueueProducer(outputHelper));

        Assert.Contains(outputHelper.Messages, output =>
            output.StartsWith("LOG|Information|Engine|Engine module starting", StringComparison.Ordinal));
        Assert.Contains(outputHelper.Messages, output =>
            output.StartsWith("QUEUE|Middle|UiNotificationEvent|", StringComparison.Ordinal)
            && output.Contains("Engine module started", StringComparison.Ordinal));
    }

    [Fact]
    public void MailboxSender_ForwardsErrorMessageAndExceptionToTestOutputHelper()
    {
        var outputHelper = new RecordingTestOutputHelper(xunitOutput);
        var logger = new TestMailboxSender(outputHelper);

        logger.Send(LogMessage.LogError(
            "Engine",
            "Engine operation failed",
            new InvalidOperationException("failure details")));

        var output = Assert.Single(outputHelper.Messages);
        Assert.Contains("LOG|Error|Engine|Engine operation failed", output);
        Assert.Contains("failure details", output);
    }

    private sealed class RecordingTestOutputHelper(
        Xunit.Abstractions.ITestOutputHelper xunitOutput) : ITestOutputHelper
    {
        public List<string> Messages { get; } = [];

        public void WriteLine(string message)
        {
            Messages.Add(message);
            xunitOutput.WriteLine(message);
        }
    }

    private sealed class TestOutputQueueProducer(ITestOutputHelper outputHelper) : IUiEventQueueProducer
    {
        public void Enqueue(UiEvent uiEvent, UiEventPriority priority)
        {
            outputHelper.WriteLine($"QUEUE|{priority}|{uiEvent.GetType().Name}|{uiEvent}");
        }
    }

    private sealed class TestMailboxSender(ITestOutputHelper outputHelper) : IMailboxSender
    {
        public void Send(LogMessage message)
        {
            var exception = message.Exception is null ? string.Empty : $"|{message.Exception}";
            outputHelper.WriteLine($"LOG|{message.Level}|{message.Category}|{message.Message}{exception}");
        }
    }
}
