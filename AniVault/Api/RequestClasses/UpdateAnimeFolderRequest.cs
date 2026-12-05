namespace AniVault.Api.RequestClasses;

public record UpdateAnimeFolderRequest (int AnimeConfigurationId, string? RelativePath);