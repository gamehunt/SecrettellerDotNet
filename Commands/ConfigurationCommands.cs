using DisCatSharp.ApplicationCommands;
using DisCatSharp.ApplicationCommands.Attributes;
using DisCatSharp.ApplicationCommands.Context;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using Secretteller.Entities;

namespace Secretteller.Commands;

public class ConfigurationCommands : ApplicationCommandsModule
{
    [SlashCommandGroup("config", "bot configuration")]
    public class Config : ApplicationCommandsModule
    {
        [SlashCommand("set_entrance_channel", "sets channel for voice room creation")]
        public async Task SetEntranceChannel(InteractionContext context, [Option("channel", "target channel"), ChannelTypes(ChannelType.Voice)] DiscordChannel channel)
        {
            Guild config = await Program.Database.FindAsync<Guild>(context.GuildId.Value);
            if(config == null) {
                config = new Guild
                {
                    Id = context.GuildId.Value
                };
                await Program.Database.AddAsync(config);
            }
            config.EntryChannelId = channel.Id;
            await Program.Database.SaveChangesAsync();
            await context.CreateResponseAsync(InteractionResponseType.ChannelMessageWithSource, new DiscordInteractionResponseBuilder()
            {
                Content = $"Set {channel.Mention} as entrance channel."
            });
        }
    }
}