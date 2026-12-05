using AniVault.Api.Extensions;
using AniVault.Api.RequestClasses;
using AniVault.Database.Context;
using AniVault.Services.Classes;
using AniVault.Services.Classes.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace AniVault.Api.Anivault;

public static class ConfigurationApis
{
    
    public static void MapConfigurationApis(this WebApplication app)
    {
        var group = app.MapGroup("/configuration");
        group.MapGet("/getAnimeConfiguration", async (AnimeConfigurationService acService) => 
            await acService.GetAnimeConfigurations())
            .UseAuthentication();
        
        group.MapGet("/getLibraryFolders", (AnimeConfigurationService acService) => 
            acService.GetLibraryFolders())
            .UseAuthentication();
        
        
        group.MapPost("/updateAnimeFolder" , async (AnimeConfigurationService acService, 
            UpdateAnimeFolderRequest request) => await acService.UpdateAnimeFolderAsync(request.AnimeConfigurationId, request.RelativePath)).UseAuthentication();
        
        group.MapPost("/updateAnimeConfiguration" , async (AnimeConfigurationService acService, 
            AnimeConfigurationDto request) => await acService.UpdateAnimeConfigurationAsync(request))
            .UseAuthentication();
        
        group.MapPost("/createLibraryFolder", [ProducesResponseType(typeof(LibraryFolderDto), StatusCodes.Status200OK)] 
                (AnimeConfigurationService acService, LibraryFolderDto folderStructure) => 
            acService.CreateLibraryFolder(folderStructure))
            .UseAuthentication();
        
        group.MapGet("/getFolderSeparator", (AnimeConfigurationService acService) => acService.GetFolderSeparator())
            .UseAuthentication();
    }
}