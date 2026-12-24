using QubaGarden.Application.Export;

namespace QubaGarden.Application.Abstractions;

/// <summary>İxrac təqvimini iCal mətninə çevirir.</summary>
public interface IIcsWriter
{
    string Write(ChannelFeed feed, DateTimeOffset generatedAt);
}
