using System.Threading.Tasks;
using NAudio.Wave;
using System;
using System.IO;
using MusicService.Core.Infrastructure.Network;
using MusicService.Core.Applic.PlaybackController;

namespace MusicService.Core.Audio;

public class AudioService
{
    private AudioFileReader? _audioReader;

    private WasapiPlayer? _outputDevice;

    private string? _currentFilePath;

    private PlaybackStopReason? _requestedStopReason;

    public event Action? TrackFinished;
    public event Action<PlaybackState>? PlaybackStateChanged;

    private float volume = 0.5f * 0.4f;

    public long CurrentPosition => _audioReader?.Position ?? 0;
    public double TotalSeconds => _audioReader?.TotalTime.TotalSeconds ?? 0;
    public double CurrentSeconds => _audioReader?.CurrentTime.TotalSeconds ?? 0;

    public void ResetFilePath() => _currentFilePath = null;

    private void OnPlaybackStopped(object? sender, StoppedEventArgs args)
    {
        if (!ReferenceEquals(sender, _outputDevice)) return;

        if (args.Exception != null)
        {
            DisposeAll();
            PlaybackStateChanged?.Invoke(PlaybackState.Stopped);
            NetworkErrorsSystem.EmitNetworkError(args.Exception, NetworkErrorType.PlaybackError);
            return;
        }

        if (_requestedStopReason != null)
        {
            _requestedStopReason = null;
            return;
        }

        PlaybackStateChanged?.Invoke(PlaybackState.Stopped);
        TrackFinished?.Invoke();
    }

    public async Task PlayAsync(string filePath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(filePath))
                throw new ArgumentException("File path cannot be empty.", nameof(filePath));

            string fullPath = Path.GetFullPath(filePath);

            if (!File.Exists(fullPath))
                throw new FileNotFoundException("Audio file was not found.", fullPath);

            if (string.Equals(fullPath, _currentFilePath, StringComparison.OrdinalIgnoreCase)
                && _audioReader != null)
            {
                if (_outputDevice != null &&
                    _outputDevice.PlaybackState != PlaybackState.Playing)
                {
                    if (_audioReader.CurrentTime >= _audioReader.TotalTime)
                    {
                        _audioReader.CurrentTime = TimeSpan.Zero;
                    }

                    _outputDevice.Play();
                    PlaybackStateChanged?.Invoke(PlaybackState.Playing);
                }

                return;
            }

            Stop(PlaybackStopReason.TrackSwitch);
            RecreateOutputDevice();

            var reader = await Task.Run(() => new AudioFileReader(fullPath));

            _audioReader = reader;
            _currentFilePath = fullPath;

            _outputDevice!.Init(reader);
            _outputDevice.Volume = volume;
            _outputDevice.Play();

            PlaybackStateChanged?.Invoke(PlaybackState.Playing);
        }
        catch (Exception ex)
        {
            DisposeAll();
            PlaybackStateChanged?.Invoke(PlaybackState.Stopped);

            NetworkErrorsSystem.EmitNetworkError(ex, NetworkErrorType.LoadingError);
        }
    }

    public void Stop(PlaybackStopReason reason = PlaybackStopReason.UserStopped)
    {
        if (_outputDevice != null)
        {
            if (_outputDevice.PlaybackState != PlaybackState.Stopped)
                _requestedStopReason = reason;

            _outputDevice.Stop();
        }

        _audioReader?.Dispose();
        _audioReader = null;
        _currentFilePath = null;

        PlaybackStateChanged?.Invoke(PlaybackState.Stopped);
    }

    public void Pause()
    {
        if (_outputDevice == null) return;

        if (_outputDevice.PlaybackState == PlaybackState.Playing)
        {
            _outputDevice.Pause();
            PlaybackStateChanged?.Invoke(PlaybackState.Paused);
        }
    }

    public void SetVolume(float volume)
    {
        this.volume = volume * 0.4f;

        if (_outputDevice != null)
            _outputDevice.Volume = this.volume;
    }

    public void Seek(double targetSeconds)
    {
        if (_audioReader != null)
        {
            double safeSeconds = Math.Clamp(targetSeconds, 0, TotalSeconds);
            _audioReader.CurrentTime = TimeSpan.FromSeconds(safeSeconds);
        }
    }

    private void RecreateOutputDevice()
    {
        if (_outputDevice != null)
        {
            var oldDevice = _outputDevice;
            _outputDevice = null;

            oldDevice.PlaybackStopped -= OnPlaybackStopped;
            oldDevice.Dispose();
        }

        _requestedStopReason = null;

        _outputDevice = new WasapiPlayerBuilder().Build();
        _outputDevice.PlaybackStopped += OnPlaybackStopped;
    }

    private void DisposeAll()
    {
        if (_outputDevice != null)
        {
            _outputDevice.PlaybackStopped -= OnPlaybackStopped;

            _outputDevice.Stop();
            _outputDevice.Dispose();
            _outputDevice = null;
        }

        _audioReader?.Dispose();
        _audioReader = null;
        _currentFilePath = null;
    }
}
