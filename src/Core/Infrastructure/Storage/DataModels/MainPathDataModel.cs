using System.Text.Json;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using MusicService.Core.Domain.Tracks;
using System.Linq;
using System;
using Avalonia.Platform;

namespace MusicService.Core.Infrastructure.Storage.DataModels;

public class MainPathDataModel: IMainPathDataModel
{
    private readonly string filePath;
    private string mainPath;
    public string DataPath => filePath;
    

    public MainPathDataModel(string directoryPath)
    {
        filePath = Path.Combine(directoryPath, "main_path.json");
        mainPath = Path.Combine(directoryPath, "tracks");
    }


    public void Init()
    {
        if (!File.Exists(filePath))
        {
            File.WriteAllText(filePath, mainPath);
        }
    }

    public async Task<string> Load()
    {
        await using FileStream openStream = File.OpenRead(filePath);

        var result = await JsonSerializer.DeserializeAsync<string>(openStream);

        return result ?? mainPath;
    }


    public async Task Save(string newPath)
    {
        await using FileStream createStream = File.Create(filePath);
        
        await JsonSerializer.SerializeAsync(createStream, newPath);

        mainPath = newPath;
    }



    public List<DownloadedTrack>? GetTracksFromDirectory()
    {
        if (!Directory.Exists(mainPath))
            return null;

        
        var trackList = new List<DownloadedTrack>();

        string[] allowedExtensions = { ".mp3", ".flac", ".wav", ".ogg", ".m4a" };

        byte[] defaultCoverBytes;

        var defaultCoverUri = new Uri("avares://MusicService/Assets/default_cover.jpg");
        
        using (var stream = AssetLoader.Open(defaultCoverUri))
        using (var ms = new MemoryStream())
        {
            stream.CopyTo(ms);
            defaultCoverBytes = ms.ToArray();
        }

        var options = new EnumerationOptions
        {
            IgnoreInaccessible = true,
            RecurseSubdirectories = true
        };

        var audioFiles = Directory.EnumerateFiles(mainPath, "*.*", options)
            .Where(file => allowedExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()));

        foreach (string path in audioFiles)
        {
            try
            {
                using var tfile = TagLib.File.Create(path);

                string name = string.IsNullOrWhiteSpace(tfile.Tag.Title)
                    ? Path.GetFileNameWithoutExtension(path)
                    : tfile.Tag.Title;

                string artist = tfile.Tag.FirstPerformer ?? "Unknown artist";

                TimeSpan duration = tfile.Properties.Duration;

                byte[] coverBytes = tfile.Tag.Pictures.Length > 0
                    ? tfile.Tag.Pictures[0].Data.Data
                    : defaultCoverBytes;

                var lyricsLink = 
                    $"https://lrclib.net/api/get?artist_name={artist.Replace(" ", "+")}&track_name={name.Replace(" ", "+")}";

                trackList.Add(new DownloadedTrack(
                    name, artist, duration, path, coverBytes, lyricsLink)
                );
            }
            catch (Exception)
            {
                
            }
        }
        
        return trackList;
    }

}