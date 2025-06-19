using DisCatSharp;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using DisCatSharp.EventArgs;
using Secretteller.Entities;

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

    [Event(DiscordEvent.VoiceStateUpdated)]
    public static Task VoiceStateUpdateHandler(DiscordClient s, VoiceStateUpdateEventArgs e) {
        _ = Task.Run(async () => {
            DiscordChannel? prev = e.Before?.Channel;
            DiscordChannel? next = e.After?.Channel;
            ulong guild = e.Guild.Id;
            Guild? cfg = await Program.Database.FindAsync<Guild>(guild);
            
            if(cfg is null) {
                return;
            }
            
            if(prev is not null) {
                VoiceRoom? room = await Utils.GetRoomFromChannel(prev);
                if(room is not null && prev.Users.Count == 0) {
                    Program.Database.Rooms.Remove(room);
                    await Program.Database.SaveChangesAsync();
                    await prev.DeleteAsync();
                }
            }
            
            if (next is not null && next.Id == cfg.EntryChannelId) {
                await Utils.CreateRoomForMember(s, next, e.After.Member); 
            }
        });
        return Task.CompletedTask;
    }
}