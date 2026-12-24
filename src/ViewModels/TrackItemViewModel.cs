using System;
using System.IO;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using MusicService.Core.Domain.Tracks;

namespace MusicService.ViewModels;

public partial class TrackItemViewModel : ObservableObject, IDisposable
{
    public BaseTrack Track { get; }

    public string Name => Track.Name;
    public string Author => Track.Artist;
    public string Duration => MainViewModel.FormatTrackDuration(Track.Duration);
    public bool IsSearchResult => Track is SearchedTrack;
    public bool IsDownloaded => Track is DownloadedTrack;

    [ObservableProperty]
    private Bitmap? coverImage;

    [ObservableProperty]
    private bool isDownloading;

    [ObservableProperty]
    private bool canAddToPlaylist;

    [ObservableProperty]
    private bool canRemoveFromPlaylist;

    [ObservableProperty]
    private bool canDeleteFromLibrary;

    public bool CanShowOptions => IsSearchResult || IsDownloaded;
    public string DownloadButtonLabel => IsDownloading ? "…" : "↓";
    public bool CanDownload => IsSearchResult && !IsDownloading;

    public TrackItemViewModel(
        BaseTrack track,
        bool canAddToPlaylist = false,
        bool canRemoveFromPlaylist = false,
        bool canDeleteFromLibrary = false)
    {
        Track = track;
        CanAddToPlaylist = canAddToPlaylist;
        CanRemoveFromPlaylist = canRemoveFromPlaylist;
        CanDeleteFromLibrary = canDeleteFromLibrary;

        if (track is DownloadedTrack downloadedTrack)
            CoverImage = CreateBitmap(downloadedTrack.CoverBytes);
    }

    partial void OnIsDownloadingChanged(bool value)
    {
        OnPropertyChanged(nameof(DownloadButtonLabel));
        OnPropertyChanged(nameof(CanDownload));
    }

    public void SetPlaylistActions(bool canAdd, bool canRemove, bool canDeleteFromLibrary)
    {
        CanAddToPlaylist = canAdd;
        CanRemoveFromPlaylist = canRemove;
        CanDeleteFromLibrary = canDeleteFromLibrary;
    }

    public void SetCover(byte[] bytes)
    {
        CoverImage?.Dispose();
        CoverImage = CreateBitmap(bytes);
    }

    internal static Bitmap? CreateBitmap(byte[]? bytes)
    {
        if (bytes == null || bytes.Length == 0)
            return null;

        try
        {
            using var stream = new MemoryStream(bytes);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }

    public void Dispose()
    {
        CoverImage?.Dispose();
        CoverImage = null;
    }
}
