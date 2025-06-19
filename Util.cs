using DisCatSharp;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using Microsoft.EntityFrameworkCore;
using Secretteller.Entities;

namespace Secretteller;

public class Utils {
    public static async Task<VoiceRoom?> GetRoomFromChannel(DiscordChannel channel) {
        return await Program.Database.Rooms.SingleOrDefaultAsync(t => t.GuildId == channel.GuildId 
        && t.ChannelId == channel.Id);
    }

    public static async Task OwnChannel(DiscordChannel channel, DiscordMember newOwner) {
        VoiceRoom? room = await GetRoomFromChannel(channel);
        if(room is null || newOwner.Id == room.Owner) {
            return;
        }

        DiscordMember oldOwner = await channel.Guild.GetMemberAsync(room.Owner);

        room.Owner = newOwner.Id;
        await Program.Database.SaveChangesAsync();

        await channel.DeleteOverwriteAsync(oldOwner);
        await channel.AddOverwriteAsync(newOwner, Permissions.ManageChannels);
    }

    public static async Task CreateRoomForMember(DiscordClient s, DiscordChannel parent, DiscordMember member) {
        var channel = await parent.Guild.CreateChannelAsync(
            $"{member.DisplayName}'s Lair", 
            ChannelType.Voice, 
            parent.Parent,
            default,
            default,
            default,
            [
                new DiscordOverwriteBuilder()
                    .SetTarget(member)
                    .Allow(Permissions.ManageChannels),
            ]);
        VoiceRoom room = new()
        {
            GuildId = channel.GuildId.Value,
            ChannelId = channel.Id,
            Owner = member.Id
        };
        await Program.Database.Rooms.AddAsync(room);
        await Program.Database.SaveChangesAsync();
        await channel.PlaceMemberAsync(member);
    }
}