using System.Threading.Tasks;
using MusicService.Core.Infrastructure.Network;
using MusicService.Core.Infrastructure.Storage;
using MusicService.Core.Sources;

namespace MusicService.Core.Applic.SearchService;

public class SearchService
{
    private ResponseDataParser _musicParser;
    private readonly Parser _parser;
    private readonly HttpService _httpService;

    public SearchService(ResponseDataParser parser)
    {
        _musicParser = parser;
        _parser = new Parser();
        _httpService = new HttpService();
    }

    public void ChangeSource(ResponseDataParser parser)
    {
        _musicParser = parser;
    }

    public async Task<SearchResult> SearchTracks(string userInput)
    {

        var link = _musicParser.FormingLink(userInput);
        var htmlDocument = await _httpService.LoadHtmlAsync(link);

        if (htmlDocument is null)
            return new SearchResult(SearchResultType.Failed, "track page not found");

        var tracks = _musicParser.ExtractTracks(htmlDocument);

        if (tracks == null) return new SearchResult(SearchResultType.Failed, "parse result is null");

        return new SearchResult(SearchResultType.Successfully, tracks, "successfuly");
    }

    public async Task<SearchResult> SearchLyrics(string lyricsUrl)
    {
        if (LyricsCache.lyrics.TryGetValue(lyricsUrl, out var cachedLyrics))
        {
            return new SearchResult(SearchResultType.Successfully, cachedLyrics, "successfully");
        }

        var document = await _httpService.GetJsonResponseAsync(lyricsUrl, null);

        if (document is null)
            return new SearchResult(SearchResultType.Failed, "lyrics page not found");

        var result = _parser.ParseLyrics(document);
        
        if (result.Lyrics == null)
        {
            LyricsCache.lyrics[lyricsUrl] = "Lyrics not found";
        }
        else
        {
            LyricsCache.lyrics[lyricsUrl] = result.Lyrics;
        }

        return result;
    }


    public async Task<SearchResult> SearchCover(string coverUrl)
    {
        var coverBytes = await _httpService.DownloadImageBytesAsync(coverUrl);

        if (coverBytes is null)
            return new SearchResult(SearchResultType.Failed, "cover page not found");

        return new SearchResult(SearchResultType.Successfully, coverBytes, "successfully");
    }
}