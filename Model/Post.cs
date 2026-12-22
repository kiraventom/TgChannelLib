using System.ComponentModel.DataAnnotations.Schema;

namespace TgChannelLib.Model;

public class Post : Item
{
    [InverseProperty(nameof(Comment.Post))]
    public List<Comment> Comments { get; } = new();

    public override string BuildLink(IChannelInfo info)
    {
        var tag = info.ChannelTag?.TrimStart('@');
        return string.IsNullOrEmpty(tag)
            ? $"https://t.me/c/{info.ChannelId}/{TelegramId}"
            : $"https://t.me/{tag}/{TelegramId}";
    }
}
