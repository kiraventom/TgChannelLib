using System.ComponentModel.DataAnnotations.Schema;

namespace TgChannelLib.Model;

public class Post : Item
{
    [InverseProperty(nameof(Comment.Post))]
    public List<Comment> Comments { get; } = new();

    public override string BuildLink(IChannelInfo info) => 
        string.IsNullOrEmpty(info.ChannelTag)
        ? $"https://t.me/c/{info.ChannelId}/{TelegramId}"
        : $"https://t.me/{info.ChannelTag[1..]}/{TelegramId}";
}
