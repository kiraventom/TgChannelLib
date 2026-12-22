using System.ComponentModel.DataAnnotations;

namespace TgChannelLib.Model;

public class ChannelMetadata
{
    [Key]
    public long ChannelId { get; set; }

    public string Username { get; set; }
}
