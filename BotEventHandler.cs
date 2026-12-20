using DisCatSharp;
using DisCatSharp.Entities;
using DisCatSharp.Enums;
using DisCatSharp.EventArgs;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;
using Secretteller.Entities;
namespace Secretteller;
using System.Text.Json;
using System.Text.Json.Serialization;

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

[Event(DiscordEvent.MessageCreated)]
public static Task MessageCreatedHandler(DiscordClient s, MessageCreateEventArgs e) {
    _ = Task.Run(async () => {
        try {
            if (e.Author.IsBot) return;
            if (e.Guild is null) return;

            if (e.Message.MessageType != MessageType.Default &&
                e.Message.MessageType != MessageType.Reply) return;

            var content = e.Message.Content.Trim();
            if (string.IsNullOrEmpty(content) || content[0] != '!') return;

            var spaceIdx = content.IndexOf(' ');
            var cmd = (spaceIdx < 0 ? content : content[..spaceIdx]).ToLowerInvariant();
            var args = spaceIdx < 0 ? "" : content[(spaceIdx + 1)..].Trim();

            if (!Commands.TryGetValue(cmd, out var responses) || responses.Length == 0)
                return;

            var template = responses[Random.Shared.Next(responses.Length)];

            var text = template
                .Replace("{issuer}", e.Author.Mention)
                .Replace("{arguments}", args)
                .Trim();

            while (text.Contains("  "))
                text = text.Replace("  ", " ");

            if (string.IsNullOrWhiteSpace(text)) return;

            // Подставляем серверные эмодзи :name: -> <:name:id> / <a:name:id>
            text = ResolveEmojis(text, e.Guild);

            await e.Channel.SendMessageAsync(text);
            await TryDeleteAsync(e.Message);
        } catch (Exception ex) {
            s.Logger.LogError(ex, "MessageCreatedHandler failed");
        }
    });
    return Task.CompletedTask;
}

private static async Task TryDeleteAsync(DiscordMessage msg) {
    try { await msg.DeleteAsync(); } catch { /* нет прав / уже удалено */ }
}

// Готовые теги <:name:id> / <a:name:id> — прячем, чтобы шорткод-регекс их не съел
private static readonly Regex CustomEmojiTagRx = new(
    @"<a?:(?<name>[A-Za-z0-9_~]+):(?<id>\d+)>",
    RegexOptions.Compiled);

// Шорткоды :name:
private static readonly Regex ShortcodeRx = new(
    @":(?<name>[A-Za-z0-9_~]+):",
    RegexOptions.Compiled);

// Заменяет :name: на <:name:id> / <a:name:id>, если такой эмодзи есть на гильдии.
// Уже корректные <:name:id> остаются как есть.
private static string ResolveEmojis(string text, DiscordGuild guild) {
    if (string.IsNullOrEmpty(text) || guild?.Emojis is null || guild.Emojis.Count == 0)
        return text;

    // Карта name -> emoji (регистронезависимо)
    var map = new Dictionary<string, DiscordEmoji>(StringComparer.OrdinalIgnoreCase);
    foreach (var em in guild.Emojis.Values) {
        if (em?.Name is null) continue;
        map[em.Name] = em;
    }

    if (map.Count == 0) return text;

    // 1) Прячем уже готовые теги, чтобы шорткод-регекс их не съел
    var stash = new List<string>();
    var stashed = CustomEmojiTagRx.Replace(text, m => {
        stash.Add(m.Value);
        return $"\u0000{stash.Count - 1}\u0000";
    });

    // 2) Меняем :name: на полный тег
    var replaced = ShortcodeRx.Replace(stashed, m => {
        var name = m.Groups["name"].Value;
        if (!map.TryGetValue(name, out var em))
            return m.Value; // неизвестный шорткод — оставляем как есть

        return em.IsAnimated
            ? $"<a:{em.Name}:{em.Id}>"
            : $"<:{em.Name}:{em.Id}>";
    });

    // 3) Возвращаем спрятанные теги
    return Regex.Replace(replaced, "\u0000(\\d+)\u0000", m => {
        var i = int.Parse(m.Groups[1].Value);
        return stash[i];
    });
}

private static Dictionary<string, string[]> Commands = new(StringComparer.OrdinalIgnoreCase);

public static void LoadCommands(string path = "commands.json") {
    if (!File.Exists(path)) {
        Console.WriteLine($"[Commands] Файл {path} не найден, команды не загружены.");
        return;
    }

    try {
        var json = File.ReadAllText(path);
        var doc = JsonSerializer.Deserialize<CommandsConfig>(json, new JsonSerializerOptions {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        });

        if (doc?.Commands is null) {
            Console.WriteLine("[Commands] Секция 'commands' отсутствует в конфиге.");
            return;
        }

        var dict = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, variants) in doc.Commands) {
            if (string.IsNullOrWhiteSpace(key) || variants is null || variants.Length == 0)
                continue;

            // Нормализуем ключ: "!ГЛАДИТЬ" -> "!гладить"
            var normalized = key.Trim().ToLowerInvariant();
            dict[normalized] = variants;
        }

        Commands = dict;
        Console.WriteLine($"[Commands] Загружено {Commands.Count} команд из {path}");
    } catch (Exception ex) {
        Console.WriteLine($"[Commands] Ошибка загрузки {path}: {ex.Message}");
    }
}

private class CommandsConfig {
    [JsonPropertyName("commands")]
    public Dictionary<string, string[]>? Commands { get; set; }
}
}
