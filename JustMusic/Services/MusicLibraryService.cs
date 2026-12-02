using JustMusic.Data;
using JustMusic.Models;
using System.Diagnostics;

namespace JustMusic.Services;

public class MusicLibraryService
{    
    private readonly AppData _appData;
    private readonly IExternalMusicService _externalMusicService;

    public MusicLibraryService(AppData appData, IExternalMusicService externalMusicService)
    {
        _appData = appData;
        _externalMusicService = externalMusicService;
    }

    public async Task<List<Song>> LoadSongsAsync()
    {
        return await _appData.GetSongsAsync();
    }

    public async Task<bool> DeleteSongAsync(Song song)
    {
        try
        {
            if (song.SourceType == SongSourceType.LocalCopy)
            {
                if (!string.IsNullOrWhiteSpace(song.FilePath) &&
                    File.Exists(song.FilePath))
                {
                    File.Delete(song.FilePath);
                }
            }

            await _appData.DeleteSongAsync(song);

            if (song.SourceType == SongSourceType.ExternalFile &&
                !string.IsNullOrWhiteSpace(song.ExternalReference))
            {
                await _externalMusicService.ReleaseAccessAsync(
                    song.ExternalReference);
            }

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Помилка видалення {song.Title}: {ex.Message}");

            return false;
        }
    }
}