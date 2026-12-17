using System;
using System.IO;
using MusicService.Core.Infrastructure.Storage.DataModels;

namespace MusicService.Core.Infrastructure.Storage;

internal static class AppDataService
{
    private static string appDataDirectory { get; } = Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "MusicService");

    private static IPlaylistsDataModel playlistsModel = new PlaylistsDataModel(appDataDirectory);
    private static IIndicesDataModel indicesModel = new IndicesDataModel(appDataDirectory);
    private static IMainPathDataModel mainPathModel = new MainPathDataModel(appDataDirectory);
    public static IPlaylistsDataModel Playlists => playlistsModel;
    public static IIndicesDataModel Indices => indicesModel;
    public static IMainPathDataModel MainPath => mainPathModel;


    public static void InitAppData()
    {
        Directory.CreateDirectory(appDataDirectory);
        mainPathModel.Init();
        playlistsModel.Init();
        indicesModel.Init();
    }
}
