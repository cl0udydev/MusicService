using System;
using System.Collections.Generic;
using Avalonia.Controls.Primitives;
using HtmlAgilityPack;
using MusicService.Core.Domain.Tracks;

namespace MusicService.Core.Sources;

public class HitmoResponseDataParser : ResponseDataParser
{
    public override string FormingLink(string userInput)
    {
        return $"https://rus.hitmos.fm/search?q={userInput.Trim().Replace(" ", "%")}";
    }

    public override List<SearchedTrack>? ExtractTracks(object inputData)
    {
        if (inputData is not HtmlDocument htmlDocument)
        {
            throw new ArgumentException("an HtmlDocument type object was expected", nameof(inputData));
        }
        
        var NodesTracksList = htmlDocument.DocumentNode.SelectNodes(
            "//li[contains(@class, 'list__item list__item--divided list__item--wide')]"
        );

        if (NodesTracksList == null) return null;

        List<SearchedTrack> searchedTracks = new();

        foreach (HtmlNode trackNode in NodesTracksList)
        {
            var nameNode = trackNode.SelectSingleNode(
                ".//a[contains(@class, 'track-item__truncate track-item__title track-item__link track-item__link--above-play')]"
            );
            var artistNode = trackNode.SelectSingleNode(
                ".//a[contains(@class, 'track-item__truncate track-item__artist track-item__link track-item__link--above-play')]"
            );
            var durationNode = trackNode.SelectSingleNode(
                ".//span[contains(@class, 'track-item__duration')]"
            );
            var coverLinkNode = trackNode.SelectSingleNode(
                ".//img[contains(@class, 'track-item__cover')]"
            );
            
            if (nameNode == null || artistNode == null || durationNode == null || coverLinkNode == null)
            {
                continue;
            }

            var name = nameNode.InnerText.Trim();
            var artist = artistNode.InnerText.Trim();

            var durationStr = durationNode.InnerText.Trim();
            TimeSpan duration = TimeSpan.Zero;

            if (TimeSpan.TryParseExact(durationStr, @"mm\:ss", null, out duration)) {}
            else if (TimeSpan.TryParseExact(durationStr, @"m\:ss", null, out duration)) {}
            else if (TimeSpan.TryParseExact(durationStr, @"h\:mm\:ss", null, out duration)) {}
            else if (TimeSpan.TryParse(durationStr, out duration)) {}

            var coverLink = coverLinkNode.GetAttributeValue("src", "")!;
            var trackPageLink = $"https://rus.hitmos.fm{nameNode.GetAttributeValue("href", "")}";
            var downloadButtonClass = "download-button download-button--primary";

            SearchedTrack track = new(name, artist, duration, trackPageLink, downloadButtonClass, coverLink);
            searchedTracks.Add(track);
        }
        if (searchedTracks.Count == 0) return null;

        return searchedTracks;

    }
    
}