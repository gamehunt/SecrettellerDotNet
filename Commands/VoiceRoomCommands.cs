using DisCatSharp.ApplicationCommands;
using DisCatSharp.ApplicationCommands.Attributes;
using DisCatSharp.ApplicationCommands.Context;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using Secretteller.Entities;

namespace Secretteller.Commands;

public class VoiceRoomCommands : ApplicationCommandsModule
{
    [SlashCommand("acquire", "Acquire empty channel")]
    public async Task Acquire(InteractionContext ctx)
    {
        DiscordMember? member = ctx.Member;
        if (member is null || member.VoiceState?.Channel is null) {
            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    {
                        Content = "You must be alone in a managed guild voice to use this command."
                    });
            return;
        }

        VoiceRoom? room = await Utils.GetRoomFromChannel(member.VoiceState.Channel);

        if(room is null || member.VoiceState.Channel.Users.Count > 1) {
            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    {
                        Content = "You must be alone in a managed guild voice to use this command."
                    });
            return;
        }

        await Utils.OwnChannel(member.VoiceState.Channel, member);
        await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder()
                {
                    Content = "Succesfully acquired channel."
                });
    }


    [SlashCommand("transfer", "Transfers channel")]
    public async Task Transfer(InteractionContext ctx, [Option("channel", "target channel"), ChannelTypes(ChannelType.Voice)] DiscordChannel channel, [Option("member", "target member")] DiscordUser user)
    {
        DiscordMember? owner = ctx.Member;
        if (owner is null) {
            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    {
                        Content = "You must be owner of managed guild voice to use this command."
                    });
            return;
        }

        VoiceRoom? room = await Utils.GetRoomFromChannel(channel);

        if(room is null || room.Owner != owner.Id) {
            await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
                new DiscordInteractionResponseBuilder()
                    {
                        Content = "You must be owner of managed guild voice to use this command."
                    });
            return;
        }
        
        DiscordMember member = await channel.Guild.GetMemberAsync(user.Id);

        await Utils.OwnChannel(channel, member);
        await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder()
                {
                    Content = "Succesfully transfered channel."
                });
    }
}