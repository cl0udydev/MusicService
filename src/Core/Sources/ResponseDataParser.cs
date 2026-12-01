using System;
using System.Collections.Generic;
using MusicService.Core.Domain.Tracks;

namespace MusicService.Core.Sources;

public abstract class ResponseDataParser
{
    public abstract string FormingLink(string userInput);
    public abstract List<SearchedTrack>? ExtractTracks(object inputData);
}