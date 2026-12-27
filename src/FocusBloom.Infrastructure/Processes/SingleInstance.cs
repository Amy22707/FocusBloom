using System.IO.Pipes;

namespace FocusBloom.Infrastructure.Processes;

public sealed class SingleInstance : IDisposable
{
    private readonly FileStream _lock;
    private readonly NamedPipeServerStream _server;
    private readonly CancellationTokenSource _stopping = new();
    private readonly Action _activate;
    private bool _disposed;

    private SingleInstance(FileStream file, string directory, Action activate)
    {
        _lock = file;
        _activate = activate;
        var name = "fb-" + Guid.NewGuid().ToString("N")[..16];
        _server = new NamedPipeServerStream(name, PipeDirection.InOut, 1,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        File.WriteAllText(Path.Combine(directory, "instance.endpoint"), $"{Environment.ProcessId}\n{name}");
        _ = ListenAsync(_stopping.Token);
    }

    public static async Task<SingleInstance?> StartOrActivateAsync(string directory, Action activate,
        Action<int>? allowForeground = null)
    {
        Directory.CreateDirectory(directory);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        while (true)
        {
            FileStream? file = null;
            try { file = new FileStream(Path.Combine(directory, "instance.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { }
            if (file is not null)
            {
                try { return new SingleInstance(file, directory, activate); }
                catch { file.Dispose(); throw; }
            }

            try
            {
                var endpoint = await File.ReadAllLinesAsync(Path.Combine(directory, "instance.endpoint"), timeout.Token).ConfigureAwait(false);
                if (endpoint.Length == 2 && int.TryParse(endpoint[0], out var processId))
                {
                    using var client = new NamedPipeClientStream(".", endpoint[1], PipeDirection.InOut,
                        PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                    await client.ConnectAsync(200, timeout.Token).ConfigureAwait(false);
                    allowForeground?.Invoke(processId);
                    await client.WriteAsync(new byte[] { 1 }, timeout.Token).ConfigureAwait(false);
                    var response = new byte[1];
                    if (await client.ReadAsync(response, timeout.Token).ConfigureAwait(false) == 1 && response[0] == 1) return null;
                }
            }
            catch (IOException) { }
            catch (TimeoutException) { }
            await Task.Delay(50, timeout.Token).ConfigureAwait(false);
        }
    }

    private async Task ListenAsync(CancellationToken stopping)
    {
        while (!stopping.IsCancellationRequested)
        {
            try
            {
                await _server.WaitForConnectionAsync(stopping);
                var request = new byte[1];
                if (await _server.ReadAsync(request, stopping) == 1 && request[0] == 1)
                {
                    _activate();
                    await _server.WriteAsync(new byte[] { 1 }, stopping);
                }
            }
            catch (OperationCanceledException) when (stopping.IsCancellationRequested) { return; }
            catch (ObjectDisposedException) when (stopping.IsCancellationRequested) { return; }
            catch (IOException) { }
            finally { if (!stopping.IsCancellationRequested && _server.IsConnected) _server.Disconnect(); }
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _stopping.Cancel();
        _server.Dispose();
        _lock.Dispose();
        _stopping.Dispose();
    }
}
