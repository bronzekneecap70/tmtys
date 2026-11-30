namespace Tmtys.Core;

/// <summary>
/// What Earl E. Adopter says. Earl speaks in the FIRST person ("I"), unlike Sensei and Deputy.
/// He is "a normal human" and slips up often. The speech bubble shows all text in capital letters.
/// </summary>
public static class EarlQuotes
{
    /// <summary>Earl's three catchphrases. He uses all of them.</summary>
    public static readonly IReadOnlyList<string> Catchphrases = new[]
    {
        "Greetings, fellow human.",
        "Take me to your speaker.",
        "I come in peace... and in stereo.",
    };

    /// <summary>Idle sayings: one new saying every 30 to 60 seconds, and on a click.</summary>
    public static readonly IReadOnlyList<string> Idle = Catchphrases.Concat(new[]
    {
        "I liked this song before it was on your planet. I mean, popular.",
        "I only listen on vinyl. And on my home planet's radio. I mean, my home TOWN's radio. Normal radio.",
        "My mustache is real. Please do not pull it.",
        "Can you hear me now? I can hear you. From a normal distance.",
        "This latte tastes like rocket fuel. I mean, coffee. Normal coffee.",
        "I am a normal human. I have two eyes. Please look at the two eyes.",
        "Left speaker, right speaker. On my planet we have nine. I mean... in Ohio. Ohio has nine.",
        "I adopted this hobby early. Like everything.",
        "Let's turn that frown into a sound wave.",
        "Echo... echo... no, that is your speakers.",
        "Plug it in, fellow human. Then plug it in again. It is tradition.",
        "That is not my UFO under the tarp. It is a food truck.",
        "I tuned in before tuning in was cool.",
        "Bass is my love language.",
        "Too loud? Where I come from, this is a whisper. I come from Ohio.",
        "Mic check, one, two... three. Humans count to three, yes?",
        "My third eye? That is a... freckle. A big one.",
    }).ToArray();

    /// <summary>What Earl says when the user opens a tab. Unknown tabs get a catchphrase.</summary>
    public static string ForTab(string tab) => tab switch
    {
        "My devices" => "These are your sound gadgets. I also have gadgets. Normal ones.",
        "Mic test" => "Say something, fellow human. I will listen with my two normal ears.",
        "Speaker test" => "Left, then right. Tell me what you hear.",
        "Fix my problem" => "Pick your problem. I fix sound. I do not fix spaceships. I mean... I do not fix CARS. Normal cars.",
        "App volumes" => "Every app has its own volume. Like every human has their own... planet. Plan! Their own plan.",
        "Settings" => "Light or dark? I prefer the dark side of the moon. The album.",
        _ => Catchphrases[0],
    };

    /// <summary>A random idle saying that is not the same as the last one.</summary>
    public static string NextIdle(Random random, string? last)
    {
        string next;
        do next = Idle[random.Next(Idle.Count)];
        while (Idle.Count > 1 && next == last);
        return next;
    }
}
