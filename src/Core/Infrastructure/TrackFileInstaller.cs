using System;
using System.IO;
using MusicService.Core.Domain.Tracks;

namespace MusicService.Core.Infrastructure;

public static class TrackFileInstaller
{
    public static string Install(string downloadedPath, SearchedTrack track)
    {
        string artist = CleanFileName(track.Artist);
        string title = CleanFileName(track.Name);

        using (var audioFile = TagLib.File.Create(downloadedPath))
        {
            audioFile.Tag.Title = track.Name;
            audioFile.Tag.Performers = new[] { track.Artist };

            audioFile.Save();
        }

        string extension = Path.GetExtension(downloadedPath);

        string fileName = string.IsNullOrWhiteSpace(artist)
            ? title
            : $"{artist} - {title}";

        string directory = Path.GetDirectoryName(downloadedPath)!;
        string targetPath = Path.Combine(directory, fileName + extension);

        targetPath = GetUniquePath(targetPath);

        if (!string.Equals(
                downloadedPath,
                targetPath,
                StringComparison.OrdinalIgnoreCase))
        {
            File.Move(downloadedPath, targetPath);
        }

        return targetPath;
    }

    public static void SetCover(string trackPath, byte[]? coverBytes)
    {
        if (coverBytes is null || coverBytes.Length == 0)
            return;

        using var file = TagLib.File.Create(trackPath);

        var picture = new TagLib.Picture(
            new TagLib.ByteVector(coverBytes))
        {
            Type = TagLib.PictureType.FrontCover,
            Description = "Cover",
            MimeType = "image/jpeg"
        };

        file.Tag.Pictures = [picture];
        file.Save();
    }

    private static string CleanFileName(string value)
    {
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(invalidChar, '_');
        }

        return value.Trim().TrimEnd('.');
    }

    private static string GetUniquePath(string path)
    {
        if (!File.Exists(path))
            return path;

        string directory = Path.GetDirectoryName(path)!;
        string name = Path.GetFileNameWithoutExtension(path);
        string extension = Path.GetExtension(path);

        int counter = 2;

        while (File.Exists(path))
        {
            path = Path.Combine(
                directory,
                $"{name} ({counter}){extension}");

            counter++;
        }

        return path;
    }
}
