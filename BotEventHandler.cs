using DisCatSharp;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using DisCatSharp.EventArgs;

namespace Secretteller;

[EventHandler]
public class BotEventHandler
{

    [Event(DiscordEvent.Ready)] // You can specify the event name in the attribute, instead of via the method name!
    public static async Task ReadyHandler(DiscordClient s, ReadyEventArgs e) { 
        Console.WriteLine($"Logged in as {s.CurrentUser.UsernameWithGlobalName}");
        await s.UpdateStatusAsync(new DiscordActivity() {
            ActivityType = ActivityType.Watching,
            Name = "за голосовыми каналами" 
        });
    }
}