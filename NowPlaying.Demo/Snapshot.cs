using System.Text.Json;

namespace NowPlaying.Demo;

/// <summary>What the app sends on every connection. Unknown fields are ignored.</summary>
public sealed record Snapshot(
    int V,
    string App,
    string AppVersion,
    DateTime At,
    string State,
    long PositionMs,
    long RemainingMs,
    IReadOnlyList<Track> Playlist)
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public static Snapshot Parse(string json) =>
        JsonSerializer.Deserialize<Snapshot>(json, Options) ?? throw new JsonException("Empty snapshot");

    /// <summary>Position of the track flagged isCurrent, or -1 when no track is (empty or finished playlist).</summary>
    public int CurrentIndex
    {
        get
        {
            for (var i = 0; i < Playlist.Count; i++)
            {
                if (Playlist[i].IsCurrent) return i;
            }

            return -1;
        }
    }

    public Track? Current => CurrentIndex < 0 ? null : Playlist[CurrentIndex];

    /// <summary>The app sends only playable tracks, so "next" is simply the entry after the current one.</summary>
    public Track? Next => CurrentIndex < 0 || CurrentIndex + 1 >= Playlist.Count ? null : Playlist[CurrentIndex + 1];
}

public sealed record Track(
    string Path,
    string Title,
    string Artist,
    string AlbumArtist,
    string Conductor,
    string Album,
    string Genre,
    string Year,
    string Grouping,
    string Comment,
    int Bpm,
    long DurationMs,
    bool IsCortina,
    bool IsCurrent = false);
