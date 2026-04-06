using System.Diagnostics;
using System.Text.Json;
using ChrisCompanion.Models;

namespace ChrisCompanion.Services;

public interface ITtsSidecarService
{
    Task<string?> GenerateSpeechAsync(string text, CancellationToken ct = default);
}

public class TtsSidecarService : IHostedService, ITtsSidecarService, IDisposable
{
    private readonly ILogger<TtsSidecarService> _logger;
    private readonly IConfiguration _configuration;
    private Process? _process;
    private StreamWriter? _stdin;
    private StreamReader? _stdout;
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private bool _isRunning;

    public TtsSidecarService(ILogger<TtsSidecarService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            try
            {
                var sidecarPath = _configuration["Tts:SidecarPath"] ?? "../tts_sidecar.py";
                var fullSidecarPath = Path.GetFullPath(sidecarPath);

                if (!File.Exists(fullSidecarPath))
                {
                    _logger.LogWarning("TTS sidecar script not found at {Path}", fullSidecarPath);
                    return;
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = "python3",
                    Arguments = $"\"{fullSidecarPath}\"",
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(fullSidecarPath) ?? Environment.CurrentDirectory
                };

                _process = Process.Start(startInfo) ?? throw new InvalidOperationException("Failed to start TTS sidecar");

                _stdin = _process.StandardInput;
                _stdout = _process.StandardOutput;

                _process.ErrorDataReceived += (sender, e) =>
                {
                    if (!string.IsNullOrEmpty(e.Data))
                        _logger.LogInformation("[TTS] {Data}", e.Data);
                };
                _process.BeginErrorReadLine();

                _isRunning = true;
                _logger.LogInformation("TTS sidecar started");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start TTS sidecar");
            }
        }, cancellationToken);
    }

    public async Task<string?> GenerateSpeechAsync(string text, CancellationToken ct = default)
    {
        if (!_isRunning || _stdin == null || _stdout == null)
        {
            _logger.LogWarning("TTS sidecar not running");
            return null;
        }

        await _semaphore.WaitAsync(ct);
        try
        {
            var request = JsonSerializer.Serialize(new { text });
            await _stdin.WriteLineAsync(request);
            await _stdin.FlushAsync();

            var timeoutSeconds = int.Parse(_configuration["Tts:TimeoutSeconds"] ?? "25");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            var responseLine = await _stdout.ReadLineAsync().WaitAsync(cts.Token);
            if (string.IsNullOrEmpty(responseLine))
                return null;

            var response = JsonSerializer.Deserialize<TtsResponse>(responseLine);
            return response?.File;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "TTS generation failed");
            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_stdin != null && _isRunning)
        {
            try
            {
                await _stdin.WriteLineAsync(JsonSerializer.Serialize(new { exit = true }));
                await _stdin.FlushAsync();
            }
            catch
            {
            }

            try
            {
                if (_process != null && !_process.WaitForExit(5000))
                    _process.Kill();
            }
            catch
            {
            }
        }

        _isRunning = false;
    }

    public void Dispose()
    {
        _semaphore?.Dispose();
        _process?.Dispose();
    }
}
