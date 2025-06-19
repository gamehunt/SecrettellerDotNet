using System.ComponentModel.DataAnnotations;

namespace Secretteller.Entities;

public class Guild
{
    [Key]
    public ulong Id { get; set; }
    public ulong? EntryChannelId { get; set; }
}