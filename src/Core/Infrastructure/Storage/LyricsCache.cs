using System.Collections.Generic;

namespace MusicService.Core.Infrastructure.Storage;

public static class LyricsCache
{
    public static Dictionary<string, string> lyrics { get; private set; } = new();
}