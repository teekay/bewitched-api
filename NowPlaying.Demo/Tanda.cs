namespace NowPlaying.Demo;

/// <summary>
/// The app does not know about tandas; this is one way a client can work them out:
/// a tanda is the run of tracks between two cortinas.
/// </summary>
public sealed record Tanda(int Position, IReadOnlyList<Track> Tracks)
{
    public int Count => Tracks.Count;

    /// <summary>
    /// The tanda the current track belongs to. Null when the playlist has no cortinas
    /// (the DJ does not work in tandas) or while a cortina is the current track.
    /// </summary>
    public static Tanda? Current(Snapshot snapshot)
    {
        var playlist = snapshot.Playlist;
        var index = snapshot.CurrentIndex;
        if (index < 0 || playlist[index].IsCortina || !playlist.Any(t => t.IsCortina)) return null;

        var first = index;
        while (first > 0 && !playlist[first - 1].IsCortina) first--;
        return new Tanda(index - first + 1, Run(playlist, first));
    }

    /// <summary>The tanda that follows a cortina. Null unless a cortina is current and tracks follow it.</summary>
    public static Tanda? Upcoming(Snapshot snapshot)
    {
        var playlist = snapshot.Playlist;
        var index = snapshot.CurrentIndex;
        if (index < 0 || !playlist[index].IsCortina) return null;

        var tracks = Run(playlist, index + 1);
        return tracks.Count == 0 ? null : new Tanda(0, tracks);
    }

    private static List<Track> Run(IReadOnlyList<Track> playlist, int from) =>
        playlist.Skip(from).TakeWhile(t => !t.IsCortina).ToList();
}
