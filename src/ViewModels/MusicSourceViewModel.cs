using System;
using CommunityToolkit.Mvvm.Input;
using MusicService.Core.Sources;

namespace MusicService.ViewModels;

public sealed class MusicSourceViewModel : ViewModelBase
{
    private readonly Action<MusicSourceViewModel> _onSelected;

    public string DisplayName { get; }
    public ResponseDataParser Parser { get; }
    public IRelayCommand SelectCommand { get; }

    public MusicSourceViewModel(
        string displayName,
        ResponseDataParser parser,
        Action<MusicSourceViewModel> onSelected)
    {
        DisplayName = displayName;
        Parser = parser;
        _onSelected = onSelected;
        SelectCommand = new RelayCommand(() => _onSelected(this));
    }
}
