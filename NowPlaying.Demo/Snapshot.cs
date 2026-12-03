using System.Text.Json;

namespace NowPlaying.Demo;

/// <summary>What the app sends on every connection. Unknown fields are ignored.</summary>
public sealed record Snapshot(
    int V,
    string App,
    string Platform,
    string AppVersion,
    DateTime At,
    IReadOnlyDictionary<string, Deck> Decks)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Snapshot Parse(string json) =>
        JsonSerializer.Deserialize<Snapshot>(json, Options) ?? throw new JsonException("Empty snapshot");

    /// <summary>A deck by name ("live", "cortinas", "staging"), or null when this app does not have it.</summary>
    public Deck? Deck(string name) => Decks.GetValueOrDefault(name);
}

/// <summary>One deck: what it is doing, and the playlists it has.</summary>
public sealed record Deck(
    string State,
    long PositionMs,
    long RemainingMs,
    long PlaylistRemainingMs,
    IReadOnlyList<Playlist> Playlists)
{
    private static readonly IReadOnlyList<Track> NoTracks = [];

    /// <summary>The playlist the deck has loaded; the others are merely open (Bewitched's staging deck).</summary>
    public Playlist? Active => Playlists.FirstOrDefault(p => p.IsActive);

    /// <summary>The tracks of the active playlist.</summary>
    public IReadOnlyList<Track> Tracks => Active?.Tracks ?? NoTracks;

    /// <summary>Position of the track flagged isCurrent, or -1 when no track is (empty or finished playlist).</summary>
    public int CurrentIndex
    {
        get
        {
            for (var i = 0; i < Tracks.Count; i++)
            {
                if (Tracks[i].IsCurrent) return i;
            }

            return -1;
        }
    }

    public Track? Current => CurrentIndex < 0 ? null : Tracks[CurrentIndex];

    /// <summary>The app sends only playable tracks, so "next" is simply the entry after the current one.</summary>
    public Track? Next => CurrentIndex < 0 || CurrentIndex + 1 >= Tracks.Count ? null : Tracks[CurrentIndex + 1];
}

/// <summary>A playlist on a deck. Only the active one can have a current track.</summary>
public sealed record Playlist(string Name, bool IsActive, IReadOnlyList<Track> Tracks);

/// <summary>
/// A track. <see cref="Meta"/> holds the tags as the DJ has them; the app may add more at any time,
/// so read the ones you need and ignore the rest.
/// </summary>
public sealed record Track(
    string Path,
    long DurationMs,
    int ActualBpm,
    bool IsCortina,
    IReadOnlyDictionary<string, JsonElement> Meta,
    bool IsCurrent = false)
{
    public string Title => Tag("title");
    public string Artist => Tag("artist");
    public string Genre => Tag("genre");
    public string Year => Tag("year");

    /// <summary>A text tag by name, or "" when the track has none.</summary>
    public string Tag(string name) =>
        Meta.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty
            : string.Empty;
}
