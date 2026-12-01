using System;

namespace MusicService.Core.Domain.Tracks;

public abstract record class BaseTrack
{
    public string Name { get; init; }
    public string Artist { get; init; }
    public TimeSpan Duration { get; init; }


    public BaseTrack(string name, string artist, TimeSpan duration)
    {
        Name = name;
        Artist = artist;
        Duration = duration;
    }

    
    public override string ToString()
    {
        return $"[🎵] {Artist} — {Name} ({Duration:mm\\:ss})";
    }

}