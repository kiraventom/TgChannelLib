using TgChannelLib.Model;
using Xunit;

namespace TgChannelLib.Tests;

public class BuildLinkTests
{
    private const long ChannelId = 1234567890L;
    private const long DiscussionGroupId = 9876543210L;

    private sealed class StubChannelInfo : IChannelInfo
    {
        public long ChannelId { get; init; } = BuildLinkTests.ChannelId;
        public long? DiscussionGroupId { get; init; } = BuildLinkTests.DiscussionGroupId;
        public string ChannelTag { get; init; }
    }

    [Theory]
    [InlineData("@sohranilki", "https://t.me/sohranilki/42")]
    [InlineData("sohranilki", "https://t.me/sohranilki/42")]
    [InlineData("@@sohranilki", "https://t.me/sohranilki/42")]
    public void Post_BuildLink_Uses_Channel_Tag(string tag, string expected)
    {
        var post = new Post { TelegramId = 42 };
        var info = new StubChannelInfo { ChannelTag = tag };

        Assert.Equal(expected, post.BuildLink(info));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("@")]
    [InlineData("@@")]
    public void Post_BuildLink_Falls_Back_To_Private_Link_When_Tag_Is_Empty(string tag)
    {
        var post = new Post { TelegramId = 42 };
        var info = new StubChannelInfo { ChannelTag = tag };

        Assert.Equal($"https://t.me/c/{ChannelId}/42", post.BuildLink(info));
    }

    [Fact]
    public void Comment_BuildLink_Uses_DiscussionGroupId()
    {
        var comment = new Comment { TelegramId = 77 };
        var info = new StubChannelInfo
        {
            ChannelTag = "@sohranilki",
            ChannelId = ChannelId,
            DiscussionGroupId = DiscussionGroupId,
        };

        Assert.Equal($"https://t.me/c/{DiscussionGroupId}/77", comment.BuildLink(info));
    }
}
