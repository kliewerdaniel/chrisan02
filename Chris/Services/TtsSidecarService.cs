using System.Diagnostics;
using System.Text.Json;
using Chris.Models;

namespace Chris.Services;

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
    private readonly TaskCompletionSource _ready = new();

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

                // Go up two levels from bin/Debug/net10.0/ to reach actual repository root
                var repoRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
                
                var startInfo = new ProcessStartInfo
                {
                    FileName = ResolvePythonBinary(),
                    Arguments = $"\"{fullSidecarPath}\" \"{repoRoot}\"",
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = repoRoot
                };

                _logger.LogInformation("TTS sidecar starting with python: {PythonPath}, args: {Arguments}, working dir: {WorkingDir}", 
                    startInfo.FileName, startInfo.Arguments, startInfo.WorkingDirectory);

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
                _ready.TrySetResult();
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
        try
        {
            await _ready.Task.WaitAsync(TimeSpan.FromSeconds(10), ct);
        }
        catch
        {
            _logger.LogWarning("TTS sidecar failed to become ready in time");
            return null;
        }
        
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

    private static string ResolvePythonBinary()
    {
        // Prefer virtual environment python if available - look in repo root
        // AppDomain.CurrentDomain.BaseDirectory is Chris/bin/Debug/net10.0/
        // Go up two levels: ../.. to get to actual repository root where venv exists
        var repoRoot = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
        
        var venvPaths = new[]
        {
            Path.Combine(repoRoot, "venv", "bin", "python3"),
            Path.Combine(repoRoot, "venv", "bin", "python"),
            Path.Combine(repoRoot, ".venv", "bin", "python3"),
            Path.Combine(repoRoot, ".venv", "bin", "python")
        };
        
        foreach (var venvPath in venvPaths)
        {
            if (File.Exists(venvPath))
            {
                try
                {
                    var p = Process.Start(new ProcessStartInfo
                    {
                        FileName = venvPath, Arguments = "--version",
                        RedirectStandardOutput = true, RedirectStandardError = true,
                        UseShellExecute = false
                    });
                    p?.WaitForExit(2000);
                    if (p?.ExitCode == 0) return venvPath;
                }
                catch { }
            }
        }
        
        // Fall back to system python
        foreach (var bin in new[] { "python3", "python" })
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo
                {
                    FileName = bin, Arguments = "--version",
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    UseShellExecute = false
                });
                p?.WaitForExit(2000);
                if (p?.ExitCode == 0) return bin;
            }
            catch { }
        }
        return "python3";
    }

    public void Dispose()
    {
        _semaphore?.Dispose();
        _process?.Dispose();
    }
}
