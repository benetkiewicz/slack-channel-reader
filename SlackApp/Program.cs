/* created by Piotr */
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

const string token = "wow-such-secret";
const string channelId = "C04B1FK6D8V";
const string outputFile = "slack_reacted_messages.json";

var http = new HttpClient();
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

var messages = await GetMessagesWithReactions(http, channelId);
await File.WriteAllTextAsync(outputFile, JsonSerializer.Serialize(messages, new JsonSerializerOptions { WriteIndented = true }));

Console.WriteLine($"Saved {messages.Count} reacted messages to {outputFile}");

static async Task<List<MessageResult>> GetMessagesWithReactions(HttpClient http, string channel)
{
    var results = new List<MessageResult>();

    var response = await http.GetAsync($"https://slack.com/api/conversations.history?channel={channel}&limit=1000");
    var body = await response.Content.ReadAsStringAsync();
    using var doc = JsonDocument.Parse(body);

    foreach (var msg in doc.RootElement.GetProperty("messages").EnumerateArray())
    {
        if (!msg.TryGetProperty("reactions", out var reactions)) continue;

        var ts = msg.GetProperty("ts").GetString()!;
        var permalink = await GetPermalink(http, channel, ts);

        var reactionList = reactions.EnumerateArray()
            .Select(r => new Reaction(
                r.GetProperty("name").GetString()!,
                r.GetProperty("count").GetInt32()))
            .ToList();

        results.Add(new MessageResult(permalink, reactionList));
    }

    return results;
}

static async Task<string> GetPermalink(HttpClient http, string channel, string ts)
{
    var linkResp = await http.GetAsync($"https://slack.com/api/chat.getPermalink?channel={channel}&message_ts={ts}");
    var linkJson = await linkResp.Content.ReadAsStringAsync();
    using var doc = JsonDocument.Parse(linkJson);
    return doc.RootElement.GetProperty("permalink").GetString()!;
}

record Reaction(string Name, int Count);
record MessageResult(string Link, List<Reaction> Reactions);
