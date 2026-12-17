using System.Threading.Tasks;
using System.Collections.Generic;
using MusicService.Core.Domain;
using MusicService.Core.Domain.Tracks;

namespace MusicService.Core.Infrastructure.Storage.DataModels;

public interface IDataModel<TData>
{
    string DataPath { get; }
    void Init();
    Task Save(TData data);
    Task<TData> Load();
}

public interface IIndicesDataModel: IDataModel<int> {}
public interface IPlaylistsDataModel: IDataModel<Dictionary<int, Playlist>> {}
public interface IMainPathDataModel: IDataModel<string>
{
    List<DownloadedTrack>? GetTracksFromDirectory();
}