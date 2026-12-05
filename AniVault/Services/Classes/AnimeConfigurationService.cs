using AniVault.Database;
using AniVault.Database.Context;
using AniVault.Services.Classes.DTOs;
using Microsoft.EntityFrameworkCore;

namespace AniVault.Services.Classes;

public class AnimeConfigurationService
{
    private const string AnimeLibraryRootName = "Anime Library";
    private readonly ILogger<AnimeConfigurationService> _log;
    private readonly AniVaultDbContext _dbContext;
    private readonly string _libraryPath;
    private readonly char _invalidChar;
    public AnimeConfigurationService(ILogger<AnimeConfigurationService> log, AniVaultDbContext context, IServiceScopeFactory scopeFactory, MalApiHttpClientService apiClientService, IConfiguration configuration)
    {
        _log = log;
        _dbContext = context;
        _libraryPath = configuration["LibraryPath"] ?? throw new InvalidOperationException("LibraryPath configuration missing");
        _invalidChar = Environment.OSVersion.Platform switch
        {
            PlatformID.Unix or PlatformID.MacOSX => '/',
            PlatformID.Win32NT or PlatformID.Win32Windows or PlatformID.Win32S => '\\',
            _ => throw new PlatformNotSupportedException(Environment.OSVersion.Platform.ToString())
        };
    }

    public async Task<List<AnimeConfigurationDto>> GetAnimeConfigurations()
    {
        return await _dbContext.AnimeConfigurations
            .OrderByDescending(ac => ac.CreationDateTime)
            .Select(ac => new AnimeConfigurationDto(ac))
            .ToListAsync();
    }

    public LibraryFolderDto GetLibraryFolders()
    {
        return GetDirectories(_libraryPath);
    }
    
    private LibraryFolderDto GetDirectories(string path)
    {
        var library = new List<LibraryFolderDto>();
        var dirInfo = new DirectoryInfo(path);

        foreach (var dir in dirInfo.GetDirectories())
        {
            var subFolders = GetSubFolders(dir);
            library.Add(new LibraryFolderDto(dir.Name, subFolders));
        }
        
        return new LibraryFolderDto(AnimeLibraryRootName, library);
    }

    private List<LibraryFolderDto> GetSubFolders(DirectoryInfo folder)
    {
        var result = folder.GetDirectories().Select(d => new LibraryFolderDto(d.Name, [])).ToList();
        return result;
    }

    [Obsolete]
    public async Task<IResult> UpdateAnimeFolderAsync(int animeConfigurationId, string? relativePath)
    {
        if (!string.IsNullOrWhiteSpace(relativePath))
        {
            var dirInfo = new DirectoryInfo(Path.Combine(_libraryPath, relativePath));
            if (!dirInfo.Exists)
            {
                return Results.BadRequest("Folder's relative path invalid");
            }
        }

        var config = await _dbContext.AnimeConfigurations.FirstOrDefaultAsync(ac => ac.AnimeConfigurationId == animeConfigurationId);

        if (config is null)
        {
            return Results.NotFound();
        }
        
        config.AnimeFolderRelativePath = relativePath;
        await _dbContext.SaveChangesAsync();
        return Results.Ok();
    }

    public IResult CreateLibraryFolder(LibraryFolderDto folderStructureRequest)
    {
        List<LibraryFolderDto> folders = folderStructureRequest.Name == AnimeLibraryRootName ? folderStructureRequest.SubFolders : [folderStructureRequest];
        // if (folderStructure.Name == AnimeLibraryRootName)
        // {
        //     folderStructure = folderStructure.SubFolders.First();
        // }
        List<string> pathsToAdd = [];
        foreach (var folderStructure in folders)
        {
            if (folderStructure.Name.IndexOfAny(Path.GetInvalidPathChars()) > 0 || folderStructure.Name.IndexOfAny(Path.GetInvalidFileNameChars()) > 0 || folderStructure.Name.Contains(_invalidChar))
            {
                return Results.BadRequest("Folder's relative path invalid");
            }

            if (!folderStructure.SubFolders.Any())
            {
                pathsToAdd.Add(Path.Combine(_libraryPath, folderStructure.Name));
                //Directory.CreateDirectory(Path.Combine(_libraryPath, folderStructure.Name));
                return Results.Ok(folderStructure);
            }
        
            if (folderStructure.SubFolders.Any(sf => sf.Name.IndexOfAny(Path.GetInvalidPathChars()) > 0) 
                || folderStructure.SubFolders.Any(sf => sf.Name.IndexOfAny(Path.GetInvalidFileNameChars()) > 0) 
                || folderStructure.SubFolders.Any(sf => sf.Name.Contains(_invalidChar)))
            {
                return Results.BadRequest("Folder's relative path invalid");
            }
        
            foreach (LibraryFolderDto folder in folderStructure.SubFolders)
            {
                pathsToAdd.Add(Path.Combine(_libraryPath, folderStructure.Name, folder.Name));
                //var newDir = Directory.CreateDirectory(Path.Combine(_libraryPath, folderStructure.Name, folder.Name));
            }
        }

        foreach (var path in pathsToAdd)
        {
            Directory.CreateDirectory(path);
        }
        return Results.Ok(folderStructureRequest);
        
    }
    
    public async Task<IResult> UpdateAnimeConfigurationAsync(AnimeConfigurationDto configurationDto)
    {
        if (configurationDto.AnimeConfigurationId <= 0)
        {
            return Results.BadRequest("Invalid Request");
        }
        
        if (string.IsNullOrWhiteSpace(configurationDto.AnimeName))
        {
            return Results.BadRequest("Invalid Request");
        }
        
        if (!string.IsNullOrWhiteSpace(configurationDto.AnimeFolderRelativePath))
        {
            var dirInfo = new DirectoryInfo(Path.Combine(_libraryPath, configurationDto.AnimeFolderRelativePath));
            if (!dirInfo.Exists)
            {
                return Results.BadRequest("Folder's relative path invalid");
            }
        }

        AnimeConfiguration? dbAnimeConf = await _dbContext.AnimeConfigurations.Where(ac => ac.AnimeConfigurationId == configurationDto.AnimeConfigurationId)
            .FirstOrDefaultAsync();
        
        if (dbAnimeConf is null)
        {
            return Results.NotFound("AnimeConfiguration not found");
        }
        
        dbAnimeConf.AnimeName = configurationDto.AnimeName;
        dbAnimeConf.MyAnimeListId = configurationDto.MyAnimeListId;
        dbAnimeConf.FileNameTemplate = configurationDto.FileNameTemplate;
        dbAnimeConf.AnimeFolderRelativePath = configurationDto.AnimeFolderRelativePath;
        dbAnimeConf.SeasonNumber = configurationDto.SeasonNumber;
        dbAnimeConf.AutoDownloadEnabled = configurationDto.AutoDownloadEnabled;
        dbAnimeConf.EpisodesNumberOffset = configurationDto.EpisodesNumberOffset;
        
        await _dbContext.SaveChangesAsync();
        return Results.Ok();
    }
    
    public char GetFolderSeparator()
    {
        return Path.DirectorySeparatorChar;
    }
}