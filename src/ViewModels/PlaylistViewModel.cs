using System;
using MusicService.Core.Domain;

namespace MusicService.ViewModels;

public sealed class PlaylistViewModel : ViewModelBase
{
    public Playlist Model { get; }
    public int Id => Model.Id;
    public bool IsBuiltIn => Id == 0;
    public bool CanDelete => !IsBuiltIn;
    public bool CanRename => !IsBuiltIn;
    public int TrackCount => Model.Tracks.Count;

    public string Name => Model.Name;

    public PlaylistViewModel(Playlist model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(TrackCount));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(CanRename));
    }
}
