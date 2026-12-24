using System.Collections.Generic;
using System.IO;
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

        allocatedIdLimit = await AppDataService.Indices.Load();
        playlists = await AppDataService.Playlists.Load();

        var baseTracks = AppDataService.MainPath.GetTracksFromDirectory();
        playlists[0] = new Playlist(0);
        playlists[0].ChangeName("Downloads");
        
        if (baseTracks != null) playlists[0].ReplaceTracks(baseTracks);

        await RecreatePlaylistsAsync();
        
        foreach (var index in Enumerable.Range(1, allocatedIdLimit - 1))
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
            try
            {
                File.Delete(track.Path);
            }
            catch
            {
                
            }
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
        var range = Enumerable.Range(allocatedIdLimit, PoolCoefficient);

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
            var tracksToRemove = playlist.Tracks
                .Where(track => !baseTracksHashSet.Contains(track))
                .ToList();

            foreach (var track in tracksToRemove)
            {
                playlist.RemoveTrack(track);
            }
        }

        await AppDataService.Playlists.Save(playlists);
    }
}