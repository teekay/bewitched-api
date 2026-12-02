using System.Text.Json;
using NowPlaying.Demo;

// Demo client for the Cabeceo / Bewitched now-playing API.
//   now-playing-demo                 find the running app and keep showing what it plays
//   now-playing-demo --once          print one raw snapshot and exit (exit code 1 if nobody answers)
//   now-playing-demo --app bewitched only look at one app
//   now-playing-demo --deck staging  show another deck: live (default), cortinas, staging (Bewitched)
//   now-playing-demo --address PATH  a pipe name or socket path to use instead of the known ones
//   now-playing-demo --interval 500  milliseconds between polls (default 1000)

var once = args.Contains("--once");
var app = Option("--app");
var address = Option("--address");
var deck = Option("--deck") ?? "live";
var interval = int.TryParse(Option("--interval"), out var ms) && ms >= 100 ? ms : 1000;

var endpoints = address != null
    ? [new Endpoint(app ?? "custom", address)]
    : Endpoint.Known().Where(e => app == null || e.App == app).ToList();
if (endpoints.Count == 0)
{
    Console.Error.WriteLine($"No known address for '{app}' on this operating system.");
    return 2;
}

if (once)
{
    var json = await FirstAnswer();
    if (json == null)
    {
        Console.Error.WriteLine("Nobody answered. Is the app running with the CONNECTED toggle on?");
        return 1;
    }

    Console.Out.Write(json);
    return 0;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

Snapshot? latest = null;
var lastPoll = DateTime.MinValue;
string? shown = null;
try
{
    while (!stop.IsCancellationRequested)
    {
        if ((DateTime.UtcNow - lastPoll).TotalMilliseconds >= interval)
        {
            lastPoll = DateTime.UtcNow;
            latest = Parse(await FirstAnswer(stop.Token));
        }

        var text = latest == null ? Screen.Waiting(endpoints) : Screen.Render(latest, deck, DateTime.UtcNow);
        if (text != shown)
        {
            shown = text;
            if (!Console.IsOutputRedirected) Console.Clear();
            Console.Out.Write(text);
        }

        await Task.Delay(100, stop.Token);
    }
}
catch (OperationCanceledException)
{
    // Ctrl+C
}

return 0;

string? Option(string name)
{
    var index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

async Task<string?> FirstAnswer(CancellationToken cancel = default)
{
    foreach (var endpoint in endpoints)
    {
        var json = await endpoint.Poll(cancel);
        if (json != null) return json;
    }

    return null;
}

static Snapshot? Parse(string? json)
{
    if (json == null) return null;
    try
    {
        return Snapshot.Parse(json);
    }
    catch (JsonException)
    {
        return null;
    }
}
