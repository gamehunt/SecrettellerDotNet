using System.Reflection;
using DisCatSharp;
using DisCatSharp.ApplicationCommands;
using DisCatSharp.Enums;
using Secretteller.Commands;

namespace Secretteller {
    class Program {
        public static BotDatabaseContext Database { get; internal set; }

        static void Main(string[] args)
        {
            MainAsync().GetAwaiter().GetResult();
        }
        
        static async Task MainAsync()
        {
            DotNetEnv.Env.Load();
            Database = new BotDatabaseContext();
            var client = new DiscordClient(
                    new DiscordConfiguration()
                    {
        				Token = DotNetEnv.Env.GetString("TOKEN"),
        				TokenType = TokenType.Bot,
        				Intents = DiscordIntents.AllUnprivileged | DiscordIntents.MessageContent,
                        AutoReconnect = true,
                        Proxy = HttpClient.DefaultProxy,
                    });
        
            client.RegisterEventHandlers(Assembly.GetExecutingAssembly());
        
            var appCommands = client.UseApplicationCommands();
        
            ulong guildId = ulong.Parse(DotNetEnv.Env.GetString("GUILD_ID"));

            appCommands.RegisterGuildCommands<UtilCommands>(guildId);
            appCommands.RegisterGuildCommands<ConfigurationCommands>(guildId);
            appCommands.RegisterGuildCommands<VoiceRoomCommands>(guildId);
        
        #if !DEBUG
            appCommands.RegisterGlobalCommands<UtilCommands>();
            appCommands.RegisterGlobalCommands<ConfigurationCommands>();
            appCommands.RegisterGlobalCommands<VoiceRoomCommands>();
        #endif
        
			BotEventHandler.LoadCommands();

            await client.ConnectAsync();
            await Task.Delay(-1);
        }
    }
}

