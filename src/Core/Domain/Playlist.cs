using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using MusicService.Core.Domain.Tracks;

namespace MusicService.Core.Domain;

// tracks playlist class 
public class Playlist
{
    public int Id { get; }
    [JsonInclude]
    public string Name { get; private set; }
    
    [JsonInclude]
    [JsonPropertyName("Tracks")]
    private List<DownloadedTrack> _tracks;

    [JsonIgnore]
    public List<DownloadedTrack> Tracks => _tracks; // kludge that weakens encapsulation

    [JsonConstructor]
    public Playlist(int id)
    {
        Id = id;
        Name = $"playlist #{Id}";
        _tracks = new();
    }


    public void AddTrack(DownloadedTrack track)
    {
        if (_tracks.Contains(track))
        {
            return;
        }
        _tracks.Add(track);
    }


    public void RemoveTrack(DownloadedTrack track)
    {
        if (!_tracks.Contains(track))
        {
            throw new ArgumentException(nameof(track));
        }
        _tracks.Remove(track);
    }


    public void ReplaceTracks(List<DownloadedTrack> tracks)
    {
        _tracks.Clear();

        foreach (DownloadedTrack track in tracks)
        {
            AddTrack(track);    
        }
    }


    public void ChangeName(string name)
    {
        Name = name;
    }
}