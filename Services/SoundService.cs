using System.IO;
using System.Reflection;
using AntiStressPet.Models;
using NAudio.Wave;

namespace AntiStressPet.Services;

/// <summary>
/// Два независимых канала NAudio:
/// - SFX (клик, падение) — мгновенно из памяти, не глушится StopLoop
/// - Loop (бег, сон) — отдельно, не мешает SFX
/// </summary>
public sealed class SoundService : IDisposable
{
    private readonly AppSettings _settings;
    private readonly object _sfxLock = new();
    private readonly object _loopLock = new();

    private readonly byte[]? _clickWav;
    private readonly byte[]? _clickAltWav;
    private readonly byte[]? _landWav;
    private readonly byte[]? _runWav;
    private readonly byte[]? _sleepWav;
    private int _clickToggle;

    private IWavePlayer? _sfxOut;
    private WaveStream? _sfxStream;

    private IWavePlayer? _loopOut;
    private WaveStream? _loopStream;
    private string? _loopKey;

    public SoundService(AppSettings settings)
    {
        _settings = settings;
        _clickWav = LoadAllBytes("sfx_click.wav");
        _clickAltWav = LoadAllBytes("sfx_click_alt.wav");
        _landWav = LoadAllBytes("sfx_land.wav");
        _runWav = LoadAllBytes("sfx_run.wav");
        _sleepWav = LoadAllBytes("sfx_sleep.wav");
    }

    /// <summary>
    /// Клик по коту: по очереди старый звук «тыка» и альтернативный (dry-fart).
    /// </summary>
    public void PlayClick()
    {
        var useAlt = (_clickToggle++ % 2) == 1;
        PlaySfx(useAlt ? _clickAltWav ?? _clickWav : _clickWav);
    }

    public void PlayMeow() => PlayClick();

    public void PlayLand() => PlaySfx(_landWav);

    public void StartRunLoop() => StartLoop(_runWav, "run");

    public void StartSleepLoop() => StartLoop(_sleepWav, "sleep");

    public void StopLoop()
    {
        lock (_loopLock)
        {
            _loopKey = null;
            DisposeLoop_NoLock();
        }
    }

    private void PlaySfx(byte[]? wav)
    {
        if (wav == null || wav.Length == 0)
            return;
        if (!_settings.SoundEnabled || _settings.Volume <= 0.01)
            return;

        lock (_sfxLock)
        {
            try
            {
                DisposeSfx_NoLock();

                var reader = new WaveFileReader(new MemoryStream(wav, writable: false));
                var volume = new VolumeWaveProvider16(reader)
                {
                    Volume = (float)Math.Clamp(_settings.Volume, 0, 1)
                };

                // DesiredLatency поменьше — быстрее старт
                var output = new WaveOutEvent { DesiredLatency = 60 };
                output.Init(volume);
                _sfxStream = reader;
                _sfxOut = output;

                output.PlaybackStopped += (_, _) =>
                {
                    lock (_sfxLock)
                    {
                        if (ReferenceEquals(_sfxOut, output))
                            DisposeSfx_NoLock();
                    }
                };

                output.Play();
            }
            catch
            {
                DisposeSfx_NoLock();
            }
        }
    }

    private void StartLoop(byte[]? wav, string key)
    {
        if (wav == null || wav.Length == 0
            || !_settings.SoundEnabled || _settings.Volume <= 0.01)
        {
            StopLoop();
            return;
        }

        lock (_loopLock)
        {
            if (_loopKey == key && _loopOut != null
                && _loopOut.PlaybackState == PlaybackState.Playing)
            {
                return;
            }

            try
            {
                DisposeLoop_NoLock();
                _loopKey = key;

                var reader = new WaveFileReader(new MemoryStream(wav, writable: false));
                var loop = new LoopStream(reader);
                var volume = new VolumeWaveProvider16(loop)
                {
                    Volume = (float)Math.Clamp(_settings.Volume, 0, 1)
                };

                var output = new WaveOutEvent { DesiredLatency = 80 };
                output.Init(volume);
                _loopStream = loop;
                _loopOut = output;
                output.Play();
            }
            catch
            {
                _loopKey = null;
                DisposeLoop_NoLock();
            }
        }
    }

    private void DisposeSfx_NoLock()
    {
        try { _sfxOut?.Stop(); } catch { /* ignore */ }
        try { _sfxOut?.Dispose(); } catch { /* ignore */ }
        try { _sfxStream?.Dispose(); } catch { /* ignore */ }
        _sfxOut = null;
        _sfxStream = null;
    }

    private void DisposeLoop_NoLock()
    {
        try { _loopOut?.Stop(); } catch { /* ignore */ }
        try { _loopOut?.Dispose(); } catch { /* ignore */ }
        try { _loopStream?.Dispose(); } catch { /* ignore */ }
        _loopOut = null;
        _loopStream = null;
    }

    private static byte[]? LoadAllBytes(string fileName)
    {
        foreach (var path in CandidatePaths(fileName))
        {
            try
            {
                if (File.Exists(path))
                    return File.ReadAllBytes(path);
            }
            catch { /* next */ }
        }

        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var resName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.Equals(fileName, StringComparison.OrdinalIgnoreCase)
                                     || n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));
            if (resName == null)
                return null;

            using var stream = asm.GetManifestResourceStream(resName);
            if (stream == null)
                return null;

            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            return ms.ToArray();
        }
        catch
        {
            return null;
        }
    }

    private static IEnumerable<string> CandidatePaths(string fileName)
    {
        var bases = new List<string>();
        try { bases.Add(AppContext.BaseDirectory); } catch { /* ignore */ }
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe))
            {
                var dir = Path.GetDirectoryName(exe);
                if (!string.IsNullOrEmpty(dir))
                    bases.Add(dir);
            }
        }
        catch { /* ignore */ }

        foreach (var b in bases.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            yield return Path.Combine(b, "Assets", fileName);
            yield return Path.Combine(b, fileName);
        }
    }

    public void Dispose()
    {
        lock (_sfxLock) DisposeSfx_NoLock();
        lock (_loopLock)
        {
            _loopKey = null;
            DisposeLoop_NoLock();
        }
    }
}
