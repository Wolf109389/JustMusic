using CommunityToolkit.Mvvm.Input;
using JustMusic.Data;
using JustMusic.Models;
using System.Diagnostics;

namespace JustMusic.Services;

public class MusicImportService
{
    private readonly AppData _appData;

    private readonly string _musicFolder;

    private readonly IExternalMusicService _externalMusicService;
    public MusicImportService(
        AppData appData, 
        IExternalMusicService externalMusicService)
    {
        _appData = appData;
        _externalMusicService = externalMusicService;

        _musicFolder = Path.Combine(
            FileSystem.AppDataDirectory,
            "Music");

        Directory.CreateDirectory(_musicFolder);
        Debug.WriteLine($"Music folder: {_musicFolder}");
    }

    public async IAsyncEnumerable<Song> PickAndCopyMusicAsync()
    {
        var files = await FilePicker.Default.PickMultipleAsync(
            new PickOptions
            {
                PickerTitle = "Виберіть музику"
            });

        if (files == null)
            yield break;

        foreach (var file in files)
        {
            if (!file.FileName.EndsWith(
                    ".mp3",
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var song = await ImportLocalFileAsync(file);

            if (song != null)
                yield return song;
        }
    }

    private async Task<Song?> ImportLocalFileAsync(FileResult file)
    {
        string destinationPath = GetUniqueFilePath(file.FileName);

        try
        {
            await using (var sourceStream = await file.OpenReadAsync())
            await using (var destinationStream = File.Create(destinationPath))
            {
                await sourceStream.CopyToAsync(destinationStream);
            }

            var song = await Task.Run(() =>
                CreateSongFromLocalFile(destinationPath));

            await _appData.AddSongAsync(song);

            return song;
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Помилка імпорту {file.FileName}: {ex.Message}");

            if (File.Exists(destinationPath))
                File.Delete(destinationPath);

            return null;
        }
    }

    private Song CreateSongFromLocalFile(string filePath)
    {
        try
        {
            using var file = TagLib.File.Create(filePath);

            return new Song
            {
                SourceType = SongSourceType.LocalCopy,

                FilePath = filePath,

                Title = file.Tag.Title
                    ?? Path.GetFileNameWithoutExtension(filePath),

                Artist = string.Join(
                    ", ",
                    file.Tag.Performers ?? []),

                Album = file.Tag.Album ?? "",

                Duration = file.Properties.Duration
            };
        }
        catch
        {
            return new Song
            {
                SourceType = SongSourceType.LocalCopy,
                FilePath = filePath,
                Title = Path.GetFileNameWithoutExtension(filePath),
                Artist = "",
                Album = "",
                Duration = TimeSpan.Zero
            };
        }
    }

    private string GetUniqueFilePath(string fileName)
    {
        fileName = Path.GetFileName(fileName);

        var destinationPath =
            Path.Combine(_musicFolder, fileName);

        if (!File.Exists(destinationPath))
            return destinationPath;

        var name = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);

        int counter = 1;

        do
        {
            destinationPath = Path.Combine(
                _musicFolder,
                $"{name} ({counter}){extension}");

            counter++;
        }
        while (File.Exists(destinationPath));

        return destinationPath;
    }

    public async Task<List<Song>> AddExternalFilesAsync()
    {
        var files =
            await _externalMusicService.PickFilesAsync();

        var addedSongs = new List<Song>();

        foreach (var file in files)
        {

            var existing =
                await _appData
                    .GetSongByExternalReferenceAsync(
                        file.Reference);

            if (existing != null)
                continue;

            var song = new Song
            {
                Title = file.Title,
                Artist = file.Artist,
                Album = file.Album,
                Duration = file.Duration,

                SourceType = SongSourceType.ExternalFile,

                ExternalReference = file.Reference,

                FilePath = string.Empty
            };

            await _appData.AddSongAsync(song);

            addedSongs.Add(song);
        }

        return addedSongs;
    }
}
