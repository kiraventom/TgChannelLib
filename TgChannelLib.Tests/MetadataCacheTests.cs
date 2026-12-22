using TgChannelLib.Model;
using Xunit;

namespace TgChannelLib.Tests;

public class MetadataCacheTests
{
    private static readonly DateTimeOffset Stamp = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    private static MetadataCache Create(int fileCacheId = 1, string path = "/a/b.jpg", long size = 100, DateTimeOffset? stamp = null)
        => new()
        {
            FileCacheId = fileCacheId,
            Path = path,
            Size = size,
            LastWriteDT = stamp ?? Stamp,
        };

    [Fact]
    public void Equals_True_And_Same_HashCode_When_All_Key_Fields_Match()
    {
        var a = Create();
        var b = Create();

        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_Ignores_FileCacheId()
    {
        var a = Create(fileCacheId: 1);
        var b = Create(fileCacheId: 2);

        Assert.True(a.Equals(b));
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void Equals_False_When_Path_Differs()
    {
        Assert.False(Create(path: "/a/b.jpg").Equals(Create(path: "/a/c.jpg")));
    }

    [Fact]
    public void Equals_False_When_LastWriteDT_Differs()
    {
        Assert.False(Create().Equals(Create(stamp: Stamp.AddSeconds(1))));
    }

    [Fact]
    public void Equals_False_When_Size_Differs()
    {
        Assert.False(Create(size: 100).Equals(Create(size: 101)));
    }

    [Fact]
    public void Equals_False_For_Null_And_Foreign_Type()
    {
        var a = Create();

        Assert.False(a.Equals(null));
        Assert.False(a.Equals("not a MetadataCache"));
    }
}
