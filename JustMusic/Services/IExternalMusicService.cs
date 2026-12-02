using JustMusic.Models;

namespace JustMusic.Services;

public interface IExternalMusicService
{
    Task<List<ExternalMusicFile>> PickFilesAsync();

    Task<Stream?> OpenReadAsync(string reference);

    Task ReleaseAccessAsync(string reference);

}

