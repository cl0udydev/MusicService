using CommunityToolkit.Mvvm.ComponentModel;
using MusicService.Core.Domain;

namespace MusicService.ViewModels;

public partial class PlaylistItemViewModel : ObservableObject
{
    public Playlist Model { get; }
    public int Id => Model.Id;

    public string Name => Model.Name;
    public int TrackCount => Model.Tracks.Count;
    public bool CanRename => Id != 0;

    public PlaylistItemViewModel(Playlist model)
    {
        Model = model;
    }

    public void Refresh()
    {
        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(TrackCount));
        OnPropertyChanged(nameof(CanRename));
    }
}
