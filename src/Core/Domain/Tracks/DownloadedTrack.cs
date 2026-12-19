using System;
using MusicService.Core.Domain;

namespace MusicService.Core.Domain.Tracks;

public class DownloadedTrack : BaseTrack, IEquatable<DownloadedTrack>
{
    public string Path { get; init; }
    public byte[] CoverBytes { get; init; }
    public string LyricsLink { get; init; }


    public DownloadedTrack(
        string name, string artist, TimeSpan duration, string path, byte[] coverBytes, string lyricsLink
    ) : base(name, artist, duration)
    {
        Path = path;
        CoverBytes = coverBytes;
        LyricsLink = lyricsLink; 
    }


    public bool Equals(DownloadedTrack? other)
    {
        return other is not null &&
            StringComparer.OrdinalIgnoreCase.Equals(Path, other.Path);
    }


    public override bool Equals(object? obj)
    {
        return obj is DownloadedTrack other &&
            StringComparer.OrdinalIgnoreCase.Equals(Path, other.Path);
    }


    public override int GetHashCode()
    {
        return StringComparer.OrdinalIgnoreCase.GetHashCode(Path);
    }
}