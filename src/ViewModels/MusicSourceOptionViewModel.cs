using System;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;

namespace MusicService.ViewModels;

public sealed class MusicSourceOptionViewModel
{
    public string DisplayName { get; }
    public ICommand SelectCommand { get; }

    public MusicSourceOptionViewModel(string displayName, Action select)
    {
        DisplayName = displayName;
        SelectCommand = new RelayCommand(select);
    }
}
