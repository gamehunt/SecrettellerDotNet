using DisCatSharp.ApplicationCommands;
using DisCatSharp.ApplicationCommands.Attributes;
using DisCatSharp.ApplicationCommands.Context;
using DisCatSharp.Entities;
using DisCatSharp.Enums;

namespace Secretteller.Commands;

public class VoiceRoomCommands : ApplicationCommandsModule
{
    [SlashCommand("ping", "Connectivity check")]
    public async Task Ping(InteractionContext ctx)
    {
        await ctx.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource,
            new DiscordInteractionResponseBuilder() {
                Content = "Pong!"
            });
    }
}