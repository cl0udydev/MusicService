using System;
using System.IO;
using Avalonia.Media.Imaging;
using MusicService.Core.Domain.Tracks;

namespace MusicService.ViewModels;

public sealed class TrackViewModel : ViewModelBase
{
    public BaseTrack Model { get; }
    public DownloadedTrack? DownloadedTrack => Model as DownloadedTrack;
    public SearchedTrack? SearchedTrack => Model as SearchedTrack;

    public string Name => Model.Name;
    public string Author => Model.Artist;
    public string Duration => FormatDuration(Model.Duration);
    public bool IsSearchResult => SearchedTrack is not null;
    public bool IsDownloaded => DownloadedTrack is not null;

    private Bitmap? _coverImage;
    public Bitmap? CoverImage
    {
        get => _coverImage;
        private set => SetProperty(ref _coverImage, value);
    }

    private bool _canAddToPlaylist;
    public bool CanAddToPlaylist
    {
        get => _canAddToPlaylist;
        set => SetProperty(ref _canAddToPlaylist, value);
    }

    private bool _canRemoveFromPlaylist;
    public bool CanRemoveFromPlaylist
    {
        get => _canRemoveFromPlaylist;
        set => SetProperty(ref _canRemoveFromPlaylist, value);
    }

    private bool _isInstalled;
    public bool IsInstalled
    {
        get => _isInstalled;
        set
        {
            if (SetProperty(ref _isInstalled, value))
                OnPropertyChanged(nameof(DownloadButtonLabel));
        }
    }

    public string DownloadButtonLabel => IsDownloading ? "…" : IsInstalled ? "✓" : "↓";

    private bool _isDownloading;
    public bool IsDownloading
    {
        get => _isDownloading;
        set
        {
            if (SetProperty(ref _isDownloading, value))
                OnPropertyChanged(nameof(DownloadButtonLabel));
        }
    }

    public TrackViewModel(DownloadedTrack track)
        : this(track, track.CoverBytes)
    {
    }

    public TrackViewModel(SearchedTrack track)
        : this(track, null)
    {
    }

    private TrackViewModel(BaseTrack track, byte[]? coverBytes)
    {
        Model = track ?? throw new ArgumentNullException(nameof(track));
        CoverImage = CreateBitmap(coverBytes);
    }

    public void SetCover(byte[]? coverBytes)
    {
        CoverImage = CreateBitmap(coverBytes);
    }

    public static Bitmap? CreateBitmap(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
            return null;

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }

    public static string FormatDuration(TimeSpan duration)
    {
        return duration.TotalHours >= 1
            ? duration.ToString(@"h\:mm\:ss")
            : duration.ToString(@"m\:ss");
    }
}
