namespace AniVault.Services.Classes.DTOs;

public record LibraryFolderDto(string Name, List<LibraryFolderDto> SubFolders);