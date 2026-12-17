using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MusicService.Core.Domain;
using MusicService.Core.Domain.Tracks;
using MusicService.Core.Infrastructure.Storage;

namespace MusicService.Core.Applic.PlaylistManager;

public class PlaylistManager
{
    private Dictionary<int, Playlist> playlists;
    public IReadOnlyDictionary<int, Playlist> Playlists => playlists;
    private int allocatedIdLimit;
    private const int PoolCoefficient = 5;
    private Queue<int> availableIds;


    private PlaylistManager()
    {
        allocatedIdLimit = 1; // stub
        playlists = new(); // stub
        availableIds = new(); // stub
    }


    public static async Task<PlaylistManager> CreateAsync()
    {
        var manager = new PlaylistManager();

        await manager.InitAsync();

        return manager;
    }


    private async Task InitAsync()
    {
        playlists[0] = new Playlist(0);
        var baseTracks = AppDataService.MainPath.GetTracksFromDirectory();
        if (baseTracks != null) playlists[0].ReplaceTracks(baseTracks);

        allocatedIdLimit = await AppDataService.Indices.Load();
        playlists = await AppDataService.Playlists.Load();
        
        foreach (var index in Enumerable.Range(1, allocatedIdLimit))
        {
            if (!playlists.ContainsKey(index))
            {
                availableIds.Enqueue(index);
            }
        }
    }


    public async Task<Playlist> CreatePlaylist()
    {
        var index = await TakeIndex();

        Playlist newPlaylist = new Playlist(index);
        playlists.Add(index, newPlaylist);

        await AppDataService.Playlists.Save(playlists);

        return newPlaylist;
    }


    public async Task DeletePlaylist(int id)
    {
        if (!playlists.Remove(id))
            throw new KeyNotFoundException($"Playlist with ID {id} was not found.");

        availableIds.Enqueue(id);

        await AppDataService.Playlists.Save(playlists);
    }


    public async Task AddTrackToPlaylist(int id, DownloadedTrack track)
    {
        if (!playlists.ContainsKey(id))
            throw new KeyNotFoundException($"Playlist with ID {id} was not found.");
        
        playlists[id].AddTrack(track);

        await AppDataService.Playlists.Save(playlists);
    }

    
    public async Task DeleteTrackFromPlaylist(int id, DownloadedTrack track)
    {
        if (!playlists.ContainsKey(id))
            throw new KeyNotFoundException($"Playlist with ID {id} was not found.");
        
        playlists[id].RemoveTrack(track);

        if (id == 0)
        {
            await RecreatePlaylistsAsync();
            return;
        }

        await AppDataService.Playlists.Save(playlists);
    }


    public async Task ChangePlaylistName(int id, string newName)
    {
        if (!playlists.ContainsKey(id))
            throw new KeyNotFoundException($"Playlist with ID {id} was not found.");
        
        playlists[id].ChangeName(newName);

        await AppDataService.Playlists.Save(playlists);
    }


    private async Task<int> TakeIndex()
    {
        if (availableIds.Count == 0)
        {
            await ExpandPool();
        }

        var index = availableIds.Dequeue();
        
        return index;
    }


    private async Task ExpandPool()
    {
        var range = Enumerable.Range(allocatedIdLimit + 1, PoolCoefficient);

        allocatedIdLimit += PoolCoefficient;

        await AppDataService.Indices.Save(allocatedIdLimit);

        foreach (var i in range)
        {
            availableIds.Enqueue(i);
        }
    }


    private async Task RecreatePlaylistsAsync()
    {
        var baseTracks = AppDataService.MainPath.GetTracksFromDirectory();

        if (baseTracks == null) return;

        var baseTracksHashSet = new HashSet<DownloadedTrack>(baseTracks);

        foreach (var playlist in playlists.Values)
        {
            foreach(var track in playlist.Tracks)
            {
                if (!baseTracksHashSet.Contains(track))
                {
                    playlist.RemoveTrack(track);
                }
            }
            
            if (playlist.Tracks.Count == 0)
            {
                playlists.Remove(playlist.Id);
                availableIds.Enqueue(playlist.Id);
            }
        }

        await AppDataService.Playlists.Save(playlists);
    }
}