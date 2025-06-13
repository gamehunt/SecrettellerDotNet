using DisCatSharp.ApplicationCommands;
using DisCatSharp.ApplicationCommands.Attributes;
using DisCatSharp.ApplicationCommands.Context;
using DisCatSharp.Entities;
using DisCatSharp.Enums;

namespace Secretteller.Commands;

public class ConfigurationCommands : ApplicationCommandsModule
{
    [SlashCommandGroup("config", "bot configuration")]
    public class Config : ApplicationCommandsModule
    {
        [SlashCommand("set_entrance_channel", "sets channel for voice room creation")]
        public async Task SetEntranceChannel(InteractionContext context, [Option("channel", "target channel"), ChannelTypes(ChannelType.Voice)] DiscordChannel channel)
        {
            await context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder()
            {
                Content = "This is first subcommand."
            });
        }
    }
}