using System.Text.Json;

namespace MusicService.Core.Applic.SearchService;

// parser html document to SearchResult => SearchService => ViewModel
public class Parser
{

    public SearchResult ParseLyrics(JsonDocument document)
    {
        string lyrics = "";
        
        if (document.RootElement.TryGetProperty("plainLyrics", out var plainLyricsElement))
        {
            lyrics = plainLyricsElement.GetString() ?? "";
        }

        if (string.IsNullOrWhiteSpace(lyrics) && document.RootElement.TryGetProperty("syncedLyrics", out var syncedElement))
        {
            lyrics = syncedElement.GetString() ?? "";
        }

        if (string.IsNullOrWhiteSpace(lyrics))
        {
            return new SearchResult(SearchResultType.Failed, "track lyrics not found");
        }

        return new SearchResult(SearchResultType.Successfully, lyrics.Trim(), "successfully");
    }

}