using System.Text;

namespace NowPlaying.Demo;

/// <summary>Turns a snapshot into the text shown in the terminal.</summary>
public static class Screen
{
    public static string Waiting(IEnumerable<Endpoint> endpoints)
    {
        var text = new StringBuilder();
        text.AppendLine("Waiting for the app...");
        text.AppendLine();
        text.AppendLine("Start Cabeceo or Bewitched and switch on");
        text.AppendLine("Settings > CONNECTED > \"Let other programs on this computer read the playlist\".");
        text.AppendLine();
        text.AppendLine("Looking at:");
        foreach (var endpoint in endpoints)
        {
            text.AppendLine($"  {endpoint.Address}");
        }

        return text.ToString();
    }

    public static string Render(Snapshot snapshot, string deckName, DateTime utcNow)
    {
        var text = new StringBuilder();
        var deck = snapshot.Deck(deckName);
        if (deck == null)
        {
            text.AppendLine($"{snapshot.App} {snapshot.AppVersion} ({snapshot.Platform})");
            text.AppendLine();
            text.AppendLine($"  This app has no '{deckName}' deck. It has: {string.Join(", ", snapshot.Decks.Keys)}");
            return text.ToString();
        }

        text.AppendLine($"{snapshot.App} {snapshot.AppVersion} ({snapshot.Platform}) · {deckName} deck · {deck.State}");
        text.AppendLine();

        if (deck.Playlists.Count > 1)
        {
            var names = deck.Playlists.Select((p, i) =>
                (p.Name.Length > 0 ? p.Name : $"#{i + 1}") + (p.IsActive ? " (active)" : ""));
            text.AppendLine($"  Playlists: {string.Join(", ", names)}");
            text.AppendLine();
        }

        var current = deck.Current;
        if (current == null)
        {
            // empty, or the playlist ran to its end and the DJ has not picked a track yet
            text.AppendLine(deck.Tracks.Count == 0 ? "  The playlist is empty." : "  No track is cued.");
            return text.ToString();
        }

        text.AppendLine($"  {(current.IsCortina ? "Cortina: " : "")}{Title(current)}");
        text.AppendLine($"  {Details(current)}");
        text.AppendLine($"  {Clock(deck, snapshot.At, utcNow)}");
        text.AppendLine($"  playlist ends in {Time(deck.PlaylistRemainingMs - (deck.State is "playing" or "waiting" ? Elapsed(snapshot.At, utcNow) : 0))}");
        text.AppendLine();

        var tanda = Tanda.Current(deck);
        if (tanda != null) text.AppendLine($"  Tanda:   {tanda.Position} of {tanda.Count}");

        var upcoming = Tanda.Upcoming(deck);
        if (upcoming != null)
        {
            var first = upcoming.Tracks[0];
            text.AppendLine($"  Up next: {Join(first.Genre, first.Artist)} ({upcoming.Count} tracks)");
        }
        else if (deck.Next is { } next)
        {
            text.AppendLine($"  Next:    {(next.IsCortina ? "cortina" : Join(Title(next), next.Artist))}");
        }

        return text.ToString();
    }

    private static string Clock(Deck deck, DateTime takenAt, DateTime utcNow)
    {
        var elapsed = Elapsed(takenAt, utcNow);
        return deck.State switch
        {
            "playing" => $"-{Time(deck.RemainingMs - elapsed)}",
            "waiting" => $"starts in {Time(deck.RemainingMs - elapsed)}",
            "paused" => $"paused at {Time(deck.PositionMs)}, -{Time(deck.RemainingMs)}",
            _ => "not playing"
        };
    }

    // between polls, count down locally from the moment the snapshot was taken
    private static long Elapsed(DateTime takenAt, DateTime utcNow) =>
        Math.Max(0, (long)(utcNow - takenAt.ToUniversalTime()).TotalMilliseconds);

    private static string Time(long millis)
    {
        var time = TimeSpan.FromMilliseconds(Math.Max(0, millis));
        return $"{(int)time.TotalMinutes}:{time.Seconds:00}";
    }

    private static string Title(Track track) =>
        track.Title.Length > 0 ? track.Title : Path.GetFileNameWithoutExtension(track.Path);

    // the app sends "0" for an untagged year
    private static string Details(Track track) => Join(track.Artist, track.Genre, track.Year == "0" ? "" : track.Year);

    private static string Join(params string[] parts) => string.Join(" · ", parts.Where(p => p.Length > 0));
}
