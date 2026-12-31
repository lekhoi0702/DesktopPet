using System.IO;
using System.IO.Pipes;

namespace DesktopPet.App.Interop;

public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Local\DesktopPet_SingleInstance_Mutex_v1";
    private const string PipeName = "DesktopPet_SingleInstance_Pipe_v1";

    private Mutex? _mutex;
    private CancellationTokenSource? _cts;

    public bool IsPrimaryInstance { get; private set; }

    public bool TryAcquire()
    {
        _mutex = new Mutex(initiallyOwned: true, MutexName, out var createdNew);
        IsPrimaryInstance = createdNew;
        return createdNew;
    }

    public void StartActivationListener(Action onSecondInstanceActivated)
    {
        if (!IsPrimaryInstance)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        _ = Task.Run(async () =>
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    await using var server = new NamedPipeServerStream(
                        PipeName,
                        PipeDirection.In,
                        1,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);

                    await server.WaitForConnectionAsync(token);
                    using var reader = new StreamReader(server);
                    var msg = await reader.ReadLineAsync(token);
                    if (string.Equals(msg, "SHOW", StringComparison.OrdinalIgnoreCase))
                    {
                        onSecondInstanceActivated();
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                    await Task.Delay(250, token).ConfigureAwait(false);
                }
            }
        }, token);
    }

    public static void SignalPrimaryInstance()
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(timeout: 500);
            using var writer = new StreamWriter(client) { AutoFlush = true };
            writer.WriteLine("SHOW");
        }
        catch
        {
            // Ignore if primary instance is shutting down
        }
    }

    public void Dispose()
    {
        try
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
        catch
        {
        }

        if (_mutex is not null)
        {
            try
            {
                if (IsPrimaryInstance)
                {
                    _mutex.ReleaseMutex();
                }
            }
            catch
            {
            }
            _mutex.Dispose();
            _mutex = null;
        }
    }
}
