using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MusicService.Core.Applic.PlaybackController;
using MusicService.Core.Applic.PlaylistManager;
using MusicService.Core.Applic.SearchService;
using MusicService.Core.Audio;
using MusicService.Core.Domain.Tracks;
using MusicService.Core.Infrastructure;
using MusicService.Core.Infrastructure.Network;
using MusicService.Core.Infrastructure.Storage;
using MusicService.Core.Sources;
using NAudio.Wave;

namespace MusicService.ViewModels;

public partial class MainViewModel : ViewModelBase, IDisposable
{
    private readonly AudioService _audioService;
    private readonly PlaybackController _playbackController;
    private readonly SearchService _searchService;
    private readonly HitmoResponseDataParser _hitmoParser;
    private readonly DispatcherTimer _playbackTimer;

    private PlaylistManager? _playlistManager;
    private string? _tracksDirectory;
    private Task _initializationTask = Task.CompletedTask;
    private int _searchVersion;
    private int _lyricsVersion;
    private bool _updatingPosition;
    private bool _isRefreshingPlaylists;
    private bool _disposed;
    private double _previousVolume = 0.5;
    private TrackItemViewModel? _pendingTrack;
    private TrackItemViewModel? _dialogTrack;
    private PlaylistItemViewModel? _dialogPlaylist;
    private PlaylistDialogMode _playlistDialogMode;

    public ObservableCollection<PlaylistItemViewModel> Playlists { get; } = new();
    public ObservableCollection<PlaylistItemViewModel> UserPlaylists { get; } = new();
    public ObservableCollection<MusicSourceOptionViewModel> MusicSources { get; } = new();
    public ObservableCollection<string> LogEntries { get; } = new();

    [ObservableProperty]
    private PlaylistItemViewModel? selectedPlaylist;

    [ObservableProperty]
    private ObservableCollection<TrackItemViewModel> displayedTracks = new();

    [ObservableProperty]
    private string searchQuery = string.Empty;

    [ObservableProperty]
    private string currentListTitle = "Your library";

    [ObservableProperty]
    private string selectedSourceName = "Hitmo";

    [ObservableProperty]
    private Bitmap? selectedSourceIcon;

    [ObservableProperty]
    private string currentTrackName = "Nothing playing";

    [ObservableProperty]
    private string currentTrackAuthor = string.Empty;

    [ObservableProperty]
    private Bitmap? currentTrackCover;

    [ObservableProperty]
    private string currentLyrics = "Select a track to view lyrics.";

    [ObservableProperty]
    private string currentPositionText = "0:00";

    [ObservableProperty]
    private string duration = "0:00";

    [ObservableProperty]
    private double durationSeconds;

    [ObservableProperty]
    private double positionSeconds;

    [ObservableProperty]
    private bool isShuffleEnabled;

    [ObservableProperty]
    private bool isRepeatEnabled;

    [ObservableProperty]
    private string playPauseGlyph = "▶";

    [ObservableProperty]
    private double volume = 0.5;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private bool isInitialized;

    [ObservableProperty]
    private bool isPlayerExpanded;

    public bool IsLibraryLoading => !IsInitialized;
    public bool IsEmptyView => IsInitialized && DisplayedTracks.Count == 0 && !IsBusy;

    [ObservableProperty]
    private bool isPlaylistDialogOpen;

    [ObservableProperty]
    private string playlistDialogTitle = string.Empty;

    [ObservableProperty]
    private string playlistDialogMessage = string.Empty;

    [ObservableProperty]
    private string playlistNameInput = string.Empty;

    [ObservableProperty]
    private bool isPlaylistNameVisible;

    [ObservableProperty]
    private bool isAddToPlaylistDialogOpen;

    [ObservableProperty]
    private string pendingTrackTitle = string.Empty;

    public MainViewModel()
    {
        _audioService = new AudioService();
        _playbackController = new PlaybackController(_audioService);
        _hitmoParser = new HitmoResponseDataParser();
        _searchService = new SearchService(_hitmoParser);

        _playbackController.CurrentTrackChanged += OnCurrentTrackChanged;
        _playbackController.PlaybackStateChanged += OnPlaybackStateChanged;

        NetworkErrorsSystem.SearchErrorTriggered += OnNetworkError;
        NetworkErrorsSystem.PlaybackErrorTriggered += OnNetworkError;
        NetworkErrorsSystem.ResourceLoadingTriggered += OnNetworkError;
        NetworkErrorsSystem.LyricsErrorTriggered += OnNetworkError;

        MusicSources.Add(new MusicSourceOptionViewModel(
            "Hitmo",
            () => SelectSource(_hitmoParser, "Hitmo")));

        _audioService.SetVolume((float)Volume);

        _playbackTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _playbackTimer.Tick += OnPlaybackTimerTick;
        _playbackTimer.Start();

        try
        {
            AppDataService.InitAppData();
            _initializationTask = InitializeAsync();
        }
        catch (Exception exception)
        {
            AddLog($"Initialization failed: {exception.Message}");
        }
    }

    private async Task InitializeAsync()
    {
        try
        {
            _tracksDirectory = await AppDataService.MainPath.Load();
            Directory.CreateDirectory(_tracksDirectory);

            _playlistManager = await PlaylistManager.CreateAsync();
            RefreshPlaylistCollections(selectLibraryIfMissing: true);

            if (Playlists.All(item => item.Id != 0))
            {
                AddLog("The built-in library (playlist 0) was not initialized by PlaylistManager.");
                return;
            }

            IsInitialized = true;
            AddLog($"Library initialized. Tracks: {Playlists.First(item => item.Id == 0).TrackCount}.");
        }
        catch (Exception exception)
        {
            AddLog($"Initialization failed: {exception.Message}");
        }
    }

    partial void OnSelectedPlaylistChanged(PlaylistItemViewModel? value)
    {
        if (_isRefreshingPlaylists)
            return;

        if (value != null)
        {
            CurrentListTitle = value.Id == 0 ? "Your library" : value.Name;
            RefreshDisplayedTracks();
        }
    }

    partial void OnPositionSecondsChanged(double value)
    {
        if (_updatingPosition || _playbackController.CurrentTrack == null)
            return;

        _audioService.Seek(value);
    }

    partial void OnVolumeChanged(double value)
    {
        _audioService.SetVolume((float)Math.Clamp(value, 0, 1));
    }

    partial void OnIsInitializedChanged(bool value)
    {
        OnPropertyChanged(nameof(IsLibraryLoading));
        OnPropertyChanged(nameof(IsEmptyView));
    }

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEmptyView));
    }

    partial void OnDisplayedTracksChanged(ObservableCollection<TrackItemViewModel> value)
    {
        OnPropertyChanged(nameof(IsEmptyView));
    }

    [RelayCommand]
    private void TogglePlayerExpanded()
    {
        IsPlayerExpanded = !IsPlayerExpanded;
    }

    private void SelectSource(ResponseDataParser parser, string sourceName)
    {
        _searchService.ChangeSource(parser);
        SelectedSourceName = sourceName;
        SelectedSourceIcon = null;
    }

    [RelayCommand]
    private async Task SearchTracksAsync()
    {
        string query = SearchQuery.Trim();
        if (string.IsNullOrWhiteSpace(query))
        {
            AddLog("Enter a track title or artist to search.");
            return;
        }

        if (IsBusy)
            return;

        IsBusy = true;
        int requestVersion = Interlocked.Increment(ref _searchVersion);

        try
        {
            SearchResult result = await _searchService.SearchTracks(query);
            if (requestVersion != _searchVersion)
                return;

            if (result.Type != SearchResultType.Successfully || result.Tracks == null)
            {
                AddLog($"Search failed: {result.Message}");
                return;
            }

            SelectedPlaylist = null;
            CurrentListTitle = $"Search results: {query}";
            ReplaceDisplayedTracks(result.Tracks.Select(track => new TrackItemViewModel(track)));

            AddLog($"Search completed. Found: {DisplayedTracks.Count}.");
            _ = LoadSearchedCoversAsync(DisplayedTracks.ToArray(), requestVersion);
        }
        catch (Exception exception)
        {
            AddLog($"Search failed: {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadSearchedCoversAsync(
        IReadOnlyCollection<TrackItemViewModel> items,
        int requestVersion)
    {
        foreach (TrackItemViewModel item in items)
        {
            if (requestVersion != _searchVersion)
                return;

            if (item.Track is not SearchedTrack searchedTrack ||
                string.IsNullOrWhiteSpace(searchedTrack.CoverLink))
                continue;

            try
            {
                SearchResult result = await _searchService.SearchCover(NormalizeCoverUrl(searchedTrack.CoverLink));
                if (requestVersion != _searchVersion)
                    return;

                if (result.CoverBytes is { Length: > 0 })
                    item.SetCover(result.CoverBytes);
            }
            catch (Exception exception)
            {
                AddLog($"Cover loading failed: {exception.Message}");
            }
        }
    }

    [RelayCommand]
    private void CreatePlaylist()
    {
        if (!IsInitialized)
            return;

        _playlistDialogMode = PlaylistDialogMode.Create;
        _dialogPlaylist = null;
        PlaylistDialogTitle = "Create playlist";
        PlaylistDialogMessage = "Enter a name for your new playlist.";
        PlaylistNameInput = string.Empty;
        IsPlaylistNameVisible = true;
        IsPlaylistDialogOpen = true;
    }

    [RelayCommand]
    private void OpenRenamePlaylist(PlaylistItemViewModel? playlist)
    {
        if (!IsInitialized || playlist == null || playlist.Id == 0)
            return;

        _playlistDialogMode = PlaylistDialogMode.Rename;
        _dialogPlaylist = playlist;
        PlaylistDialogTitle = "Rename playlist";
        PlaylistDialogMessage = "Enter the new playlist name.";
        PlaylistNameInput = playlist.Name;
        IsPlaylistNameVisible = true;
        IsPlaylistDialogOpen = true;
    }

    [RelayCommand]
    private void OpenDeletePlaylist(PlaylistItemViewModel? playlist)
    {
        if (!IsInitialized || playlist == null || playlist.Id == 0)
            return;

        _playlistDialogMode = PlaylistDialogMode.Delete;
        _dialogPlaylist = playlist;
        PlaylistDialogTitle = "Delete playlist";
        PlaylistDialogMessage = $"Delete \"{playlist.Name}\"? Tracks in your library will not be deleted.";
        PlaylistNameInput = string.Empty;
        IsPlaylistNameVisible = false;
        IsPlaylistDialogOpen = true;
    }

    [RelayCommand]
    private void CancelPlaylistDialog()
    {
        IsPlaylistDialogOpen = false;
        _dialogPlaylist = null;
        _dialogTrack = null;
        _playlistDialogMode = PlaylistDialogMode.None;
    }

    [RelayCommand]
    private async Task ConfirmPlaylistDialogAsync()
    {
        if (_playlistManager == null || !IsInitialized)
            return;

        try
        {
            switch (_playlistDialogMode)
            {
                case PlaylistDialogMode.Create:
                {
                    string name = PlaylistNameInput.Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        AddLog("Playlist name cannot be empty.");
                        return;
                    }

                    var created = await _playlistManager.CreatePlaylist();
                    await _playlistManager.ChangePlaylistName(created.Id, name);
                    RefreshPlaylistCollections();
                    SelectedPlaylist = Playlists.FirstOrDefault(item => item.Id == created.Id);
                    AddLog($"Created playlist: {name}.");
                    break;
                }
                case PlaylistDialogMode.Rename:
                {
                    if (_dialogPlaylist == null || _dialogPlaylist.Id == 0)
                        return;

                    string name = PlaylistNameInput.Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        AddLog("Playlist name cannot be empty.");
                        return;
                    }

                    await _playlistManager.ChangePlaylistName(_dialogPlaylist.Id, name);
                    _dialogPlaylist.Refresh();
                    if (SelectedPlaylist?.Id == _dialogPlaylist.Id)
                        CurrentListTitle = name;
                    AddLog($"Renamed playlist to: {name}.");
                    break;
                }
                case PlaylistDialogMode.Delete:
                {
                    if (_dialogPlaylist == null || _dialogPlaylist.Id == 0)
                        return;

                    int deletedId = _dialogPlaylist.Id;
                    string deletedName = _dialogPlaylist.Name;
                    bool wasSelected = SelectedPlaylist?.Id == deletedId;

                    if (_playbackController.Playlist?.Id == deletedId)
                        _playbackController.StopTrack();

                    await _playlistManager.DeletePlaylist(deletedId);
                    RefreshPlaylistCollections(selectLibraryIfMissing: wasSelected);
                    AddLog($"Deleted playlist: {deletedName}.");
                    break;
                }
                case PlaylistDialogMode.DeleteLibraryTrack:
                {
                    if (_dialogTrack?.Track is not DownloadedTrack track)
                        return;

                    if (_playbackController.CurrentTrack?.Equals(track) == true)
                        _playbackController.StopTrack();

                    await _playlistManager.DeleteTrackFromPlaylist(0, track);
                    RefreshPlaylistCollections(selectLibraryIfMissing: true);
                    AddLog($"Deleted from library: {track.Artist} — {track.Name}.");
                    break;
                }
            }

            CancelPlaylistDialog();
        }
        catch (Exception exception)
        {
            AddLog($"Playlist operation failed: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task PlayTrackAsync(TrackItemViewModel? item)
    {
        if (item?.Track is not DownloadedTrack downloadedTrack || SelectedPlaylist == null)
            return;

        int index = SelectedPlaylist.Model.Tracks.FindIndex(track => track.Equals(downloadedTrack));
        if (index < 0)
        {
            AddLog("The selected track is no longer in this playlist.");
            return;
        }

        try
        {
            _playbackController.ChangePlaylist(SelectedPlaylist.Model, index);
            await _playbackController.PlayTrackAsync();
        }
        catch (Exception exception)
        {
            AddLog($"Playback failed: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task DownloadTrackAsync(TrackItemViewModel? item)
    {
        if (item?.Track is not SearchedTrack searchedTrack || item.IsDownloading)
            return;

        item.IsDownloading = true;
        try
        {
            await InstallTrackAsync(searchedTrack);
        }
        finally
        {
            item.IsDownloading = false;
        }
    }


    private async Task InstallTrackAsync(SearchedTrack searchedTrack)
    {
        await _initializationTask;

        if (_playlistManager == null ||
            string.IsNullOrWhiteSpace(_tracksDirectory) ||
            !IsInitialized)
        {
            AddLog("The music library is not ready yet.");
            return;
        }

        if (IsBusy)
            return;

        IsBusy = true;

        try
        {
            Directory.CreateDirectory(_tracksDirectory);

            string? downloadedPath = await WebDownloader.DownloadFileByButtonClassAsync(
                _tracksDirectory,
                searchedTrack.HtmlClass,
                searchedTrack.PageLink);

            if (string.IsNullOrWhiteSpace(downloadedPath) || !File.Exists(downloadedPath))
            {
                AddLog($"Download failed: no file was saved for \"{searchedTrack.Name}\".");
                return;
            }

            string installedPath = await Task.Run(
                () => TrackFileInstaller.Install(downloadedPath, searchedTrack));

            if (string.IsNullOrWhiteSpace(installedPath) || !File.Exists(installedPath))
            {
                AddLog($"Installation failed for \"{searchedTrack.Name}\": the final file was not found.");
                return;
            }

            byte[] coverBytes = Array.Empty<byte>();

            if (!string.IsNullOrWhiteSpace(searchedTrack.CoverLink))
            {
                try
                {
                    SearchResult coverResult = await _searchService.SearchCover(
                        NormalizeCoverUrl(searchedTrack.CoverLink));

                    coverBytes = coverResult.CoverBytes ?? Array.Empty<byte>();
                }
                catch (Exception exception)
                {
                    AddLog($"Cover loading failed: {exception.Message}");
                }
            }

            if (coverBytes.Length > 0)
            {
                try
                {
                    await Task.Run(
                        () => TrackFileInstaller.SetCover(installedPath, coverBytes));
                }
                catch (Exception exception)
                {
                    AddLog($"Cover embedding failed: {exception.Message}");
                }
            }

            string lyricsLink = BuildLyricsLink(
                searchedTrack.Artist,
                searchedTrack.Name);

            var downloadedTrack = new DownloadedTrack(
                searchedTrack.Name,
                searchedTrack.Artist,
                searchedTrack.Duration,
                installedPath,
                coverBytes,
                lyricsLink);

            await _playlistManager.AddTrackToPlaylist(0, downloadedTrack);

            RefreshPlaylistCollections();

            if (SelectedPlaylist?.Id == 0)
                RefreshDisplayedTracks();

            AddLog($"Installed: {searchedTrack.Artist} — {searchedTrack.Name}.");
        }
        catch (Exception exception)
        {
            AddLog($"Could not install \"{searchedTrack.Name}\": {exception.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }


    [RelayCommand]
    private void OpenAddToPlaylist(TrackItemViewModel? item)
    {
        if (item?.Track is not DownloadedTrack downloadedTrack || SelectedPlaylist?.Id != 0)
            return;

        if (UserPlaylists.Count == 0)
        {
            AddLog("Create a playlist before adding tracks to it.");
            return;
        }

        _pendingTrack = item;
        PendingTrackTitle = $"{downloadedTrack.Artist} — {downloadedTrack.Name}";
        IsAddToPlaylistDialogOpen = true;
    }

    [RelayCommand]
    private async Task AddTrackToSelectedPlaylistAsync(PlaylistItemViewModel? targetPlaylist)
    {
        if (_playlistManager == null || _pendingTrack?.Track is not DownloadedTrack track ||
            targetPlaylist == null || targetPlaylist.Id == 0)
            return;

        try
        {
            await _playlistManager.AddTrackToPlaylist(targetPlaylist.Id, track);
            targetPlaylist.Refresh();
            if (SelectedPlaylist?.Id == targetPlaylist.Id)
                RefreshDisplayedTracks();

            AddLog($"Added \"{track.Name}\" to {targetPlaylist.Name}.");
            CancelAddToPlaylist();
        }
        catch (Exception exception)
        {
            AddLog($"Could not add track to playlist: {exception.Message}");
        }
    }

    [RelayCommand]
    private void CancelAddToPlaylist()
    {
        IsAddToPlaylistDialogOpen = false;
        _pendingTrack = null;
        PendingTrackTitle = string.Empty;
    }

    [RelayCommand]
    private void OpenDeleteLibraryTrack(TrackItemViewModel? item)
    {
        if (!IsInitialized || SelectedPlaylist?.Id != 0 ||
            item?.Track is not DownloadedTrack downloadedTrack)
            return;

        _dialogTrack = item;
        _dialogPlaylist = null;
        _playlistDialogMode = PlaylistDialogMode.DeleteLibraryTrack;
        PlaylistDialogTitle = "Delete from library";
        PlaylistDialogMessage = $"Delete the local audio file for \"{downloadedTrack.Name}\"? It will also be removed from playlists that contain it.";
        PlaylistNameInput = string.Empty;
        IsPlaylistNameVisible = false;
        IsPlaylistDialogOpen = true;
    }

    [RelayCommand]
    private async Task RemoveTrackFromPlaylistAsync(TrackItemViewModel? item)
    {
        if (_playlistManager == null || SelectedPlaylist == null || SelectedPlaylist.Id == 0 ||
            item?.Track is not DownloadedTrack downloadedTrack)
            return;

        try
        {
            int playlistId = SelectedPlaylist.Id;
            await _playlistManager.DeleteTrackFromPlaylist(playlistId, downloadedTrack);
            SelectedPlaylist.Refresh();
            RefreshDisplayedTracks();
            AddLog($"Removed \"{downloadedTrack.Name}\" from {SelectedPlaylist.Name}.");
        }
        catch (Exception exception)
        {
            AddLog($"Could not remove track: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task TogglePlayPauseAsync()
    {
        if (_playbackController.CurrentTrack == null)
            return;

        if (_playbackController.PlaybackState == PlaybackState.Playing)
            _playbackController.PauseTrack();
        else
            await _playbackController.PlayTrackAsync();
    }

    [RelayCommand]
    private async Task NextTrackAsync()
    {
        await _playbackController.PlayNextTrackAsync();
    }

    [RelayCommand]
    private async Task PreviousTrackAsync()
    {
        await _playbackController.PlayPreviousTrackAsync();
    }

    [RelayCommand]
    private void ToggleShuffle()
    {
        _playbackController.ChangeShuffle();
        IsShuffleEnabled = _playbackController.IsShuffle;
    }

    [RelayCommand]
    private void ToggleRepeat()
    {
        _playbackController.ChangeLooped();
        IsRepeatEnabled = _playbackController.IsLooped;
    }

    [RelayCommand]
    private void ToggleMute()
    {
        if (Volume > 0)
        {
            _previousVolume = Volume;
            Volume = 0;
        }
        else
        {
            Volume = _previousVolume > 0 ? _previousVolume : 0.5;
        }
    }

    private void RefreshPlaylistCollections(bool selectLibraryIfMissing = false)
    {
        if (_playlistManager == null)
            return;

        int? previousSelectedId = SelectedPlaylist?.Id;
        var existingById = Playlists.ToDictionary(item => item.Id, item => item);
        var updatedItems = _playlistManager.Playlists.Values
            .OrderBy(item => item.Id)
            .Select(model =>
            {
                if (!existingById.TryGetValue(model.Id, out PlaylistItemViewModel? viewModel))
                    viewModel = new PlaylistItemViewModel(model);
                else
                    viewModel.Refresh();

                return viewModel;
            })
            .ToList();

        _isRefreshingPlaylists = true;
        try
        {
            Playlists.Clear();
            UserPlaylists.Clear();

            foreach (PlaylistItemViewModel item in updatedItems)
            {
                Playlists.Add(item);
                if (item.Id != 0)
                    UserPlaylists.Add(item);
            }

            PlaylistItemViewModel? selected = previousSelectedId.HasValue
                ? Playlists.FirstOrDefault(item => item.Id == previousSelectedId.Value)
                : null;

            if (selected == null && selectLibraryIfMissing)
                selected = Playlists.FirstOrDefault(item => item.Id == 0);

            if (selected == null && previousSelectedId.HasValue)
                selected = Playlists.FirstOrDefault(item => item.Id == 0);

            SelectedPlaylist = selected;
        }
        finally
        {
            _isRefreshingPlaylists = false;
        }

        if (SelectedPlaylist != null)
        {
            CurrentListTitle = SelectedPlaylist.Id == 0 ? "Your library" : SelectedPlaylist.Name;
            RefreshDisplayedTracks();
        }
        else
        {
            UpdateTrackActionAvailability();
        }
    }

    private void RefreshDisplayedTracks()
    {
        if (SelectedPlaylist == null)
            return;

        bool canAdd = SelectedPlaylist.Id == 0 && UserPlaylists.Count > 0;
        bool canRemove = SelectedPlaylist.Id != 0;
        bool canDeleteFromLibrary = SelectedPlaylist.Id == 0;
        ReplaceDisplayedTracks(SelectedPlaylist.Model.Tracks.Select(track => new TrackItemViewModel(
            track,
            canAddToPlaylist: canAdd,
            canRemoveFromPlaylist: canRemove,
            canDeleteFromLibrary: canDeleteFromLibrary)));
    }

    private void ReplaceDisplayedTracks(System.Collections.Generic.IEnumerable<TrackItemViewModel> newItems)
    {
        foreach (TrackItemViewModel oldItem in DisplayedTracks)
            oldItem.Dispose();

        DisplayedTracks = new ObservableCollection<TrackItemViewModel>(newItems);
        UpdateTrackActionAvailability();
    }

    private void UpdateTrackActionAvailability()
    {
        bool canAdd = SelectedPlaylist?.Id == 0 && UserPlaylists.Count > 0;
        bool canRemove = SelectedPlaylist != null && SelectedPlaylist.Id != 0;
        bool canDeleteFromLibrary = SelectedPlaylist?.Id == 0;

        foreach (TrackItemViewModel item in DisplayedTracks)
        {
            item.SetPlaylistActions(
                canAdd && item.IsDownloaded,
                canRemove && item.IsDownloaded,
                canDeleteFromLibrary && item.IsDownloaded);
        }
    }

    private void OnCurrentTrackChanged()
    {
        Dispatcher.UIThread.Post(() =>
        {
            DownloadedTrack? track = _playbackController.CurrentTrack;
            if (track == null)
                return;

            CurrentTrackName = track.Name;
            CurrentTrackAuthor = track.Artist;
            CurrentTrackCover?.Dispose();
            CurrentTrackCover = TrackItemViewModel.CreateBitmap(track.CoverBytes);
            Duration = FormatTrackDuration(track.Duration);
            DurationSeconds = Math.Max(0, track.Duration.TotalSeconds);

            _updatingPosition = true;
            PositionSeconds = 0;
            _updatingPosition = false;
            CurrentPositionText = "0:00";

            CurrentLyrics = "Loading lyrics...";
            int requestVersion = Interlocked.Increment(ref _lyricsVersion);
            _ = LoadLyricsAsync(track, requestVersion);
        });
    }

    private async Task LoadLyricsAsync(DownloadedTrack track, int requestVersion)
    {
        if (string.IsNullOrWhiteSpace(track.LyricsLink))
        {
            if (requestVersion == _lyricsVersion)
                CurrentLyrics = "Lyrics are unavailable.";
            return;
        }

        try
        {
            SearchResult result = await _searchService.SearchLyrics(track.LyricsLink);
            if (requestVersion != _lyricsVersion)
                return;

            CurrentLyrics = result.Type == SearchResultType.Successfully &&
                            !string.IsNullOrWhiteSpace(result.Lyrics)
                ? result.Lyrics
                : "Lyrics not found.";
        }
        catch (Exception exception)
        {
            if (requestVersion == _lyricsVersion)
            {
                CurrentLyrics = "Could not load lyrics.";
                AddLog($"Lyrics loading failed: {exception.Message}");
            }
        }
    }

    private void OnPlaybackStateChanged(PlaybackState state)
    {
        Dispatcher.UIThread.Post(() =>
        {
            PlayPauseGlyph = state == PlaybackState.Playing ? "Ⅱ" : "▶";
            IsShuffleEnabled = _playbackController.IsShuffle;
            IsRepeatEnabled = _playbackController.IsLooped;
        });
    }

    private void OnPlaybackTimerTick(object? sender, EventArgs e)
    {
        UpdatePlaybackPosition();
    }

    private void UpdatePlaybackPosition()
    {
        double totalSeconds = _audioService.TotalSeconds;
        double currentSeconds = _audioService.CurrentSeconds;

        if (totalSeconds > 0)
        {
            DurationSeconds = totalSeconds;
            Duration = FormatTrackDuration(TimeSpan.FromSeconds(totalSeconds));
        }

        _updatingPosition = true;
        PositionSeconds = Math.Clamp(currentSeconds, 0, Math.Max(0, DurationSeconds));
        _updatingPosition = false;
        CurrentPositionText = FormatTrackDuration(TimeSpan.FromSeconds(Math.Max(0, currentSeconds)));
    }

    private void OnNetworkError(Exception exception)
    {
        AddLog(exception.Message);
    }

    private void AddLog(string message)
    {
        string line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        Dispatcher.UIThread.Post(() =>
        {
            LogEntries.Insert(0, line);
            while (LogEntries.Count > 100)
                LogEntries.RemoveAt(LogEntries.Count - 1);
        });
    }

    private static string BuildLyricsLink(string artist, string title)
    {
        return "https://lrclib.net/api/get?artist_name=" + Uri.EscapeDataString(artist) +
               "&track_name=" + Uri.EscapeDataString(title);
    }

    private static string NormalizeCoverUrl(string coverUrl)
    {
        if (Uri.TryCreate(coverUrl, UriKind.Absolute, out Uri? absoluteUri))
            return absoluteUri.ToString();

        return new Uri(new Uri("https://rus.hitmos.fm/"), coverUrl).ToString();
    }

    internal static string FormatTrackDuration(TimeSpan value)
    {
        return value.TotalHours >= 1
            ? value.ToString(@"h\:mm\:ss")
            : value.ToString(@"m\:ss");
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _playbackTimer.Stop();
        _playbackTimer.Tick -= OnPlaybackTimerTick;

        _playbackController.CurrentTrackChanged -= OnCurrentTrackChanged;
        _playbackController.PlaybackStateChanged -= OnPlaybackStateChanged;

        NetworkErrorsSystem.SearchErrorTriggered -= OnNetworkError;
        NetworkErrorsSystem.PlaybackErrorTriggered -= OnNetworkError;
        NetworkErrorsSystem.ResourceLoadingTriggered -= OnNetworkError;
        NetworkErrorsSystem.LyricsErrorTriggered -= OnNetworkError;

        _playbackController.StopTrack();
        CurrentTrackCover?.Dispose();
        foreach (TrackItemViewModel item in DisplayedTracks)
            item.Dispose();
    }

    private enum PlaylistDialogMode
    {
        None,
        Create,
        Rename,
        Delete,
        DeleteLibraryTrack
    }
}
