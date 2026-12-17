using System;

namespace MusicService.Core.Domain.Tracks;

public record class SearchedTrack : BaseTrack
{
    public string PageLink { get; init; }
    public string HtmlClass { get; init; }
    public string CoverLink { get; init; }


    public SearchedTrack(
        string name, string artist, TimeSpan duration, string pageLink, string htmlClass ,string coverLink
    ) : base(name, artist, duration)
    {
        PageLink = pageLink;
        HtmlClass = htmlClass;
        CoverLink = coverLink;
    }
}