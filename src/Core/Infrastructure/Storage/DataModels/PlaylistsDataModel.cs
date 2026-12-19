using System.Text.Json;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using MusicService.Core.Domain;
using System.Linq;

namespace MusicService.Core.Infrastructure.Storage.DataModels;

public class PlaylistsDataModel: IPlaylistsDataModel
{
    private readonly string filePath;
    public string DataPath => filePath;
    

    public PlaylistsDataModel(string directoryPath)
    {
        filePath = Path.Combine(directoryPath, "playlists.json");
    }


    public void Init()
    {
        if (!File.Exists(filePath)) 
        {
            File.WriteAllText(filePath, "{}");
        }
    }


    public async Task<Dictionary<int, Playlist>> Load()
    {
        var options = new JsonSerializerOptions
        {
            IncludeFields = true,
            PropertyNameCaseInsensitive = true
        };

        await using FileStream openStream = File.OpenRead(filePath);

        var result = await JsonSerializer.DeserializeAsync<Dictionary<int, Playlist>>(openStream, options);



        result = result?.Where(pair => pair.Key != 0)
        .ToDictionary(pair => pair.Key, pair => pair.Value);

        return result ?? new Dictionary<int, Playlist>();
    }


    public async Task Save(Dictionary<int, Playlist> playlists)
    {
        var options = new JsonSerializerOptions
        {
            IncludeFields = true, // force read private readonly field in playlists
            WriteIndented = true  // make json readable for people
        };

        await using FileStream createStream = File.Create(filePath);

        Dictionary<int, Playlist> withoutZeroPlaylists = playlists
        .Where(pair => pair.Key != 0)
        .ToDictionary(pair => pair.Key, pair => pair.Value);

        await JsonSerializer.SerializeAsync(createStream, withoutZeroPlaylists, options);
    }
}