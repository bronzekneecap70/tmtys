using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace Tmtys.App.Services;

/// <summary>A message for the user when the relay cannot take a report.</summary>
public sealed class RelayException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The family relay (the same small Cloudflare Worker as Settings Sensei). It turns a report into an issue in the
/// owner's private inbox. The program talks only to the relay, and only when the user clicks Send.
/// </summary>
public static class Relay
{
    public const string BaseUrl = "https://sensei-relay.quiet-lantern-b36d.workers.dev";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TakeMeToYourSpeaker/1.0");
        client.DefaultRequestHeaders.Add("X-Settings-Sensei", "1"); // the relay only answers family programs
        return client;
    }

    public static async Task PostAsync(string path, object body)
    {
        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await Http.PostAsync(BaseUrl + path, content);
            if (!response.IsSuccessStatusCode) throw new RelayException(response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => "Too many messages in a short time. Wait a minute and try again.",
                HttpStatusCode.BadRequest => "The relay did not accept the text. Write a bit more and try again.",
                _ => "The relay had a problem. Try again later.",
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new RelayException("Earl could not reach the relay. Check your internet connection and try again.", ex);
        }
    }
}
