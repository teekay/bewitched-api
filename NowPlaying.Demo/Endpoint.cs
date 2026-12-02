using System.IO.Pipes;
using System.Net.Sockets;
using System.Text;

namespace NowPlaying.Demo;

/// <summary>
/// Where an app listens. The whole protocol: connect, read until the app hangs up.
/// </summary>
public sealed record Endpoint(string App, string Address)
{
    /// <summary>Every address an app may listen at on this operating system.</summary>
    public static IReadOnlyList<Endpoint> Known()
    {
        if (OperatingSystem.IsWindows())
        {
            return
            [
                new Endpoint("cabeceo", "cabeceo-now-playing"),
                new Endpoint("cabeceo-avalonia", "cabeceo-avalonia-now-playing"),
                new Endpoint("bewitched", "bewitched-now-playing")
            ];
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (OperatingSystem.IsMacOS())
        {
            return
            [
                new Endpoint("cabeceo-avalonia",
                    Path.Combine(home, "Library", "Application Support", "Cabeceo", "now-playing.sock"))
            ];
        }

        var dataHome = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        if (string.IsNullOrEmpty(dataHome)) dataHome = Path.Combine(home, ".local", "share");
        return [new Endpoint("cabeceo-avalonia", Path.Combine(dataHome, "cabeceo", "now-playing.sock"))];
    }

    /// <summary>
    /// One poll. Null means nobody answered: the app is not running, the API is switched
    /// off, or the app was busy this instant. Just try again on the next poll.
    /// </summary>
    public async Task<string?> Poll(CancellationToken cancel = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            await using var stream = await Connect(timeout.Token);
            using var reader = new StreamReader(stream, new UTF8Encoding(false));
            var json = await reader.ReadToEndAsync(timeout.Token);
            return json.Length == 0 ? null : json;
        }
        catch (Exception e) when (e is IOException or SocketException or TimeoutException
                                      or OperationCanceledException or UnauthorizedAccessException
                                      or ArgumentException)
        {
            cancel.ThrowIfCancellationRequested();
            return null;
        }
    }

    private async Task<Stream> Connect(CancellationToken cancel)
    {
        if (OperatingSystem.IsWindows())
        {
            // a pipe name, or the full \\.\pipe\name form
            var name = Address.StartsWith(@"\\.\pipe\", StringComparison.Ordinal) ? Address[9..] : Address;
            var pipe = new NamedPipeClientStream(".", name, PipeDirection.In, PipeOptions.Asynchronous);
            try
            {
                await pipe.ConnectAsync(500, cancel);
                return pipe;
            }
            catch
            {
                await pipe.DisposeAsync();
                throw;
            }
        }

        var socket = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await socket.ConnectAsync(new UnixDomainSocketEndPoint(Address), cancel);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }
}
