using System.Text.Json.Serialization;
using AniVault.Database;

namespace AniVault.Services.Classes.DTOs;

[method: JsonConstructor]
public record AnimeConfigurationDto(
    int AnimeConfigurationId,
    string AnimeName,
    int? MyAnimeListId,
    string? FileNameTemplate,
    string? AnimeFolderRelativePath,
    short SeasonNumber,
    bool AutoDownloadEnabled,
    short? EpisodesNumberOffset,
    DateTime CreationDateTime)
{
    public AnimeConfigurationDto(AnimeConfiguration dbClass) : this(
        dbClass.AnimeConfigurationId,
        dbClass.AnimeName,
        dbClass.MyAnimeListId,
        dbClass.FileNameTemplate,
        dbClass.AnimeFolderRelativePath,
        dbClass.SeasonNumber,
        dbClass.AutoDownloadEnabled,
        dbClass.EpisodesNumberOffset,
        dbClass.CreationDateTime
    )
    {
    }
}