# Now-playing API for Cabeceo and Bewitched

Cabeceo and Bewitched (tango DJ software) can tell other programs on the same computer
what is in the playlist and what is playing. Use it to build your own display: the current
tanda on a projector, "now playing / up next" on a second screen, an overlay for a stream.

This repository holds the description of the API and a small demo client you can start from.

> **Experimental.** The format may still change between app versions. Check the `v` field
> and ignore fields you do not know.

## What it is

- **Read-only.** A program can read the playlist; it cannot control the app.
- **Same computer only.** Nothing is opened to the network.
- **Off by default.** The DJ switches it on in the app:
  *Settings → CONNECTED → "Let other programs on this computer read the playlist and what
  is playing"*. The address appears under the toggle.
- **Ask and get an answer.** Your program connects, the app sends one snapshot of the
  current state and hangs up. To stay up to date, ask again about once a second.

## Where to connect

| App | Windows (named pipe) | Linux (Unix socket) | macOS (Unix socket) |
| --- | --- | --- | --- |
| Cabeceo | `\\.\pipe\cabeceo-now-playing` | `~/.local/share/cabeceo/now-playing.sock` | `~/Library/Application Support/Cabeceo/now-playing.sock` |
| Cabeceo, `win-next` build | `\\.\pipe\cabeceo-next-now-playing` | | |
| Bewitched | `\\.\pipe\bewitched-now-playing` | | |

On Linux, `~/.local/share` is `$XDG_DATA_HOME` when that is set. If you do not know which
app is running, try each address in turn.

## The exchange

1. Connect.
2. Read until the app closes the connection. You get one line of UTF-8 JSON ending in a
   newline.
3. That is all. Do not send anything.

If connecting fails, the app is not running, the toggle is off, or the app was busy at that
instant. Try again on your next poll.

## The snapshot

The app has several decks. Each deck has a state and one or more playlists; each playlist
has tracks. One playlist per deck is active: the one the deck plays from.

| Deck | What it is | Which apps |
| --- | --- | --- |
| `live` | What the dancers hear | all |
| `cortinas` | The DJ's cortinas. In Cabeceo this deck only holds the list and never plays | all |
| `staging` | Where the DJ prepares and pre-listens (the Preparation tab) | Bewitched |

```json
{"v":1,"app":"bewitched","platform":"win","appVersion":"2.1.0-beta.5","at":"2026-12-02T21:14:03.120Z",
 "decks":{
   "live":{
     "state":"playing","positionMs":41000,"remainingMs":131000,"playlistRemainingMs":1420000,
     "playlists":[
       {"name":"","isActive":true,"tracks":[
         {"path":"/music/Di Sarli/Bahia Blanca.flac","durationMs":172000,"actualBpm":62,"isCortina":false,"isCurrent":true,
          "meta":{"title":"Bahía Blanca","artist":"Carlos Di Sarli","albumArtist":"Carlos Di Sarli","conductor":"",
                  "genre":"Tango","year":"1957","album":"","comment":"","rating":3,"grouping":"","bpm":62,"replayGain":-0.59}},
         {"path":"/music/Di Sarli/El amanecer.flac","durationMs":158000,"actualBpm":60,"isCortina":false,
          "meta":{"title":"El amanecer","artist":"Carlos Di Sarli","genre":"Tango","year":"1954","…":"…"}}
       ]}
     ]},
   "cortinas":{"state":"stopped","positionMs":0,"remainingMs":0,"playlistRemainingMs":0,
               "playlists":[{"name":"","isActive":true,"tracks":[]}]},
   "staging":{"state":"stopped","positionMs":0,"remainingMs":0,"playlistRemainingMs":0,
              "playlists":[
                {"name":"Preparation","isActive":false,"tracks":[]},
                {"name":"Valses 1935.m3u8","isActive":true,"tracks":[]}
              ]}
 }}
```

(Shown on several lines for reading; the app sends it as one line.)

| Field | Meaning |
| --- | --- |
| `v` | Format version. `1` today |
| `app` | `cabeceo` or `bewitched` |
| `platform` | Which build of the app: `win`, `win-next`, `osx-arm64`, `osx-x64` or `linux-x64` |
| `appVersion` | Version of the app |
| `at` | When the snapshot was taken (UTC) |
| `decks` | The decks, by name. A deck the app does not have is simply not there |

Each deck:

| Field | Meaning |
| --- | --- |
| `state` | `playing`, `paused`, `waiting` or `stopped` |
| `positionMs` | Position in the current track. `0` unless playing or paused |
| `remainingMs` | The countdown the DJ sees: time left in the track while playing, time left in the gap while waiting, `0` when stopped |
| `playlistRemainingMs` | The DJ's "time left in the playlist" figure for the active playlist: the rest of the current track, the tracks after it at their adjusted tempo, and the pauses between them. A cortina the app will fade out early counts only up to its fade-out |
| `playlists` | The deck's playlists. `live` and `cortinas` have one. `staging` has every playlist the DJ has open: the first is always the staging playlist itself, the rest are whatever else is open |

Each playlist:

| Field | Meaning |
| --- | --- |
| `name` | What the DJ sees on the tab; empty where the app shows no name. Shown in the DJ's language, so do not match on it |
| `isActive` | `true` on the playlist the deck plays from. At most one per deck |
| `tracks` | The whole playlist, in order |

Each track:

| Field | Meaning |
| --- | --- |
| `path` | The file |
| `durationMs` | Length after the DJ's tempo change |
| `actualBpm` | Tempo as it plays, after the DJ's tempo change; `0` when unknown. The tagged tempo is `meta.bpm` |
| `isCortina` | Whether the DJ's app treats it as a cortina |
| `isCurrent` | `true` on at most one track per deck, always in the active playlist: the one playing, paused, about to start, or cued. Absent on all others |
| `meta` | The track's tags, as the DJ has them |

`meta` is a dictionary and it will grow: new tags can appear in any app version. Read the
ones you need and ignore the rest. Today it holds:

| Tag | Meaning |
| --- | --- |
| `title`, `artist`, `albumArtist`, `conductor`, `album`, `genre`, `grouping`, `comment` | Text; empty when not tagged |
| `year` | Text; `"0"` when not tagged |
| `rating` | The DJ's rating, a whole number; `0` when not rated |
| `bpm` | The tagged tempo; `0` when not tagged |
| `replayGain` | The tagged volume correction in dB |

Things to know:

- **For "what are the dancers hearing", read `decks.live`** and its active playlist.
- **On `staging`, the deck's state belongs to the active playlist.** When the DJ pre-listens
  to a tune in another open playlist, that playlist becomes the active one.
- **`waiting` is the silence between two tracks.** The track marked `isCurrent` is already
  the one about to start, and `remainingMs` counts down to its start.
- **`stopped` usually has a current track**: the one that will play when the DJ presses
  play. After the playlist has played to its end, no track is current until the DJ picks one.
- **An empty playlist** is `"tracks":[]` with no current track.
- **Tracks the app cannot play are left out** (missing or broken files), so the next track
  is simply the entry after the current one.
- **There is no "tanda" field.** Not every DJ plays in tandas. If yours does, a tanda is
  the run of tracks between two cortinas; see `NowPlaying.Demo/Tanda.cs`.
- **There is no "orchestra" or "singer" tag.** Use `artist`, `albumArtist`, `conductor`
  or `grouping` in `meta`, depending on how the DJ tags their music.
- **Count down yourself between polls**: `remainingMs` and `playlistRemainingMs`, minus the
  time passed since `at`.

New fields, decks and playlists may appear at any time without `v` changing. If a field is removed
or changes meaning, `v` goes up.

## Minimal clients

Python, Linux or macOS:

```python
import json, os, socket

path = os.path.expanduser("~/.local/share/cabeceo/now-playing.sock")   # Linux
# path = os.path.expanduser("~/Library/Application Support/Cabeceo/now-playing.sock")  # macOS

with socket.socket(socket.AF_UNIX) as s:
    s.connect(path)
    data = b"".join(iter(lambda: s.recv(65536), b""))

snapshot = json.loads(data)
live = snapshot["decks"]["live"]
active = next((p for p in live["playlists"] if p["isActive"]), {"tracks": []})
current = next((t for t in active["tracks"] if t.get("isCurrent")), None)
print(live["state"], "-", current["meta"]["title"] if current else "nothing")
```

Python, Windows:

```python
import json

with open(r"\\.\pipe\cabeceo-now-playing", "rb") as pipe:
    snapshot = json.loads(pipe.read())
```

Node, any system:

```js
const net = require("net");

const address = process.platform === "win32"
  ? "\\\\.\\pipe\\cabeceo-now-playing"
  : `${process.env.HOME}/.local/share/cabeceo/now-playing.sock`;

let data = "";
net.connect(address)
  .on("data", chunk => (data += chunk))
  .on("end", () => console.log(JSON.parse(data).decks.live.state))
  .on("error", () => console.log("not available right now"));
```

## The demo client

`NowPlaying.Demo` is a small terminal program with no dependencies beyond the
[.NET 10 SDK](https://dotnet.microsoft.com/download). It finds the running app, asks once a
second and shows a deck's current track, a countdown, the position in the tanda and what is next.

```
cd NowPlaying.Demo
dotnet run                      # live view
dotnet run -- --once            # print one raw snapshot and exit
dotnet run -- --app bewitched   # only look at one app
dotnet run -- --deck staging    # show another deck: live (default), cortinas, staging
dotnet run -- --address <pipe name or socket path>
dotnet run -- --interval 500    # milliseconds between polls
```

| File | What to read it for |
| --- | --- |
| `Endpoint.cs` | The addresses, and the whole protocol: connect, read to the end |
| `Snapshot.cs` | The decks, playlists and tracks, and reading tags from `meta` |
| `Tanda.cs` | Working out the tanda from the cortinas |
| `Screen.cs` | The countdown between polls |

## Licence

MIT. Copy whatever is useful.
