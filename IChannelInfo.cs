namespace TgChannelLib;

public interface IChannelInfo
{
    public long ChannelId { get; }
    public long? DiscussionGroupId { get; }

    public string ChannelTag { get; }
}

