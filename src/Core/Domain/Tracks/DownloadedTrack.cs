using System;
using MusicService.Core.Domain;

namespace MusicService.Core.Domain.Tracks;

public record class DownloadedTrack : BaseTrack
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
}