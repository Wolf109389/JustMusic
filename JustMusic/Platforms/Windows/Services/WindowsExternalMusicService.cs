using JustMusic.Models;
using JustMusic.Services;

namespace JustMusic.Platforms.Windows.Services;

public class WindowsExternalMusicService : IExternalMusicService
{
    public async Task<List<ExternalMusicFile>> PickFilesAsync()
    {
        var results = await FilePicker.Default.PickMultipleAsync(
            new PickOptions
            {
                PickerTitle = "Select music files"
            });
        
        var files = new List<ExternalMusicFile>();

        if (results == null)
            return files;

        foreach (var result in results)
        {
            if (string.IsNullOrWhiteSpace(result.FullPath))
                continue;

            var musicFile = new ExternalMusicFile
            {
                FileName = result.FileName,

                Reference = result.FullPath,

                Title =
                    Path.GetFileNameWithoutExtension(
                        result.FileName),

                Artist = "Unknown Artist",

                Album = "",

                Duration = TimeSpan.Zero
            };

            try
            {
                using var tagFile =
                    TagLib.File.Create(result.FullPath);

                musicFile.Title =
                    tagFile.Tag.Title
                    ?? musicFile.Title;

                musicFile.Artist =
                    tagFile.Tag.Performers.Length > 0
                        ? string.Join(
                            ", ",
                            tagFile.Tag.Performers)
                        : "Unknown Artist";

                musicFile.Album =
                    tagFile.Tag.Album ?? "";

                musicFile.Duration =
                    tagFile.Properties.Duration;
            }
            catch
            {
            }

            files.Add(musicFile);
        }

        return files;
    }

    public Task<Stream?> OpenReadAsync(string reference)
    {

        if (!File.Exists(reference))
            return Task.FromResult<Stream?>(null);

        Stream stream =
            File.Open(
                reference,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

        return Task.FromResult<Stream?>(stream);
    }

    public Task ReleaseAccessAsync(string reference)
    {
        return Task.CompletedTask;
    }
}
