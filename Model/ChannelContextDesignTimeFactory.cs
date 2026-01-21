using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Serilog;

namespace TgChannelLib.Model;

public abstract class ChannelContextDesignTimeFactory : IDesignTimeDbContextFactory<ChannelContext>
{
    public ChannelContext CreateDbContext(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .WriteTo.Console()
            .CreateLogger();

        if (!TryGetChannelInfo(args, out var channelInfo))
            throw new NotSupportedException("Failed to parse args");

        var paths = BuildAppPaths();
        var builder = new DbContextOptionsBuilder<ChannelContext>();

        SetContextOptions(builder, paths, channelInfo);
        return new ChannelContext(builder.Options);
    }

    protected abstract bool TryGetChannelInfo(string[] args, out IChannelInfo channelInfo);
    protected abstract IAppPaths BuildAppPaths();

    public static void SetContextOptions(DbContextOptionsBuilder options, IAppPaths paths, IChannelInfo channelInfo)
    {
        var dbPath = BuildDbPath(paths, channelInfo);
        options.UseSqlite($"Data Source={dbPath};");
    }

    public static string BuildDbPath(IAppPaths paths, IChannelInfo channelInfo)
    {
        return Path.Combine(paths.AppDataDir, $"{channelInfo.ChannelId}.db");
    }
}

