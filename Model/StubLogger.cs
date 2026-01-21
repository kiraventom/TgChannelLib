using Serilog;
using Serilog.Events;

namespace TgChannelLib;

public class LoggerStub : ILogger
{
    public void Write(LogEvent logEvent)
    {
    }
}

