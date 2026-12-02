using Android.App;
using Android.Content;
using Android.Provider;
using JustMusic.Models;
using JustMusic.Services;
using System.Diagnostics;
using Microsoft.Maui.ApplicationModel;

namespace JustMusic.Platforms.Android.Services;

public class AndroidExternalMusicService : IExternalMusicService
{
    public const int PickMusicRequestCode = 501;

    private static TaskCompletionSource<List<ExternalMusicFile>>?
        _pickFilesTask;

    public Task<List<ExternalMusicFile>> PickFilesAsync()
    {
        var activity = Platform.CurrentActivity;

        if (activity == null)
        {
            return Task.FromResult(
                new List<ExternalMusicFile>());
        }

        _pickFilesTask =
            new TaskCompletionSource<List<ExternalMusicFile>>();

        var intent = new Intent(Intent.ActionOpenDocument);

        intent.AddCategory(Intent.CategoryOpenable);
        intent.SetType("audio/*");

        intent.PutExtra(
            Intent.ExtraAllowMultiple,
            true);

        intent.AddFlags(
            ActivityFlags.GrantReadUriPermission |
            ActivityFlags.GrantPersistableUriPermission);

        activity.StartActivityForResult(
            intent,
            PickMusicRequestCode);

        return _pickFilesTask.Task;
    }

    public static void HandleActivityResult(Result resultCode,
                                            Intent? data)
    {
        if (_pickFilesTask == null)
            return;

        var files = new List<ExternalMusicFile>();

        if (resultCode != Result.Ok || data == null)
        {
            _pickFilesTask.SetResult(files);
            _pickFilesTask = null;
            return;
        }

        var resolver =
            global::Android.App.Application.Context.ContentResolver;

        if (resolver == null)
        {
            _pickFilesTask.SetResult(files);
            _pickFilesTask = null;
            return;
        }

        // Користувач вибрав кілька файлів
        if (data.ClipData != null)
        {
            for (int i = 0;
                 i < data.ClipData.ItemCount;
                 i++)
            {
                var uri =
                    data.ClipData.GetItemAt(i)?.Uri;

                if (uri == null)
                    continue;

                AddUri(
                    uri,
                    resolver,
                    files);
            }
        }

        // Вибраний один файл
        else if (data.Data != null)
        {
            AddUri(
                data.Data,
                resolver,
                files);
        }

        _pickFilesTask.SetResult(files);
        _pickFilesTask = null;
    }

    private static void AddUri( global::Android.Net.Uri uri,
                                ContentResolver resolver,
                                List<ExternalMusicFile> files)
    {
        try
        {
            resolver.TakePersistableUriPermission(
                uri,
                ActivityFlags.GrantReadUriPermission);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Persist URI error: {ex.Message}");
        }

        files.Add(CreateExternalMusicFile(uri, resolver));
    }

    private static string? GetFileName( ContentResolver resolver,
                                        global::Android.Net.Uri uri)
    {
        using var cursor = resolver.Query(
            uri,
            null,
            null,
            null,
            null);

        if (cursor == null)
            return null;

        int nameIndex =
            cursor.GetColumnIndex(
                IOpenableColumns.DisplayName);

        if (nameIndex < 0 ||
            !cursor.MoveToFirst())
        {
            return null;
        }

        return cursor.GetString(nameIndex);
    }

    public Task<Stream?> OpenReadAsync(string reference)
    {
        return Task.Run<Stream?>(() =>
        {

            var uri =
                global::Android.Net.Uri.Parse(reference);

            if (uri == null)
                return null;



            return global::Android.App.Application.Context
                .ContentResolver?
                .OpenInputStream(uri);
        });
    }

    private static ExternalMusicFile CreateExternalMusicFile( global::Android.Net.Uri uri,
                                                              ContentResolver resolver)
    {
        var fileName =
            GetFileName(resolver, uri)
            ?? "Unknown";

        var result = new ExternalMusicFile
        {
            FileName = fileName,
            Reference = uri.ToString(),

            Title = Path.GetFileNameWithoutExtension(fileName),
            Artist = "Unknown Artist",
            Album = "",
            Duration = TimeSpan.Zero
        };

        try
        {
            using var retriever =
                new global::Android.Media.MediaMetadataRetriever();

            retriever.SetDataSource(
                global::Android.App.Application.Context,
                uri);

            result.Title =
                retriever.ExtractMetadata(
                    global::Android.Media.MetadataKey.Title)
                ?? result.Title;

            result.Artist =
                retriever.ExtractMetadata(
                    global::Android.Media.MetadataKey.Artist)
                ?? "Unknown Artist";

            result.Album =
                retriever.ExtractMetadata(
                    global::Android.Media.MetadataKey.Album)
                ?? "";

            var durationText =
                retriever.ExtractMetadata(
                    global::Android.Media.MetadataKey.Duration);

            if (long.TryParse(durationText, out var durationMs))
            {
                result.Duration =
                    TimeSpan.FromMilliseconds(durationMs);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"Metadata error: {ex.Message}");
        }

        return result;
    }

    public Task ReleaseAccessAsync(string reference)
    {
        try
        {
            var uri =
                global::Android.Net.Uri.Parse(reference);

            if (uri != null)
            {
                global::Android.App.Application.Context
                    .ContentResolver?
                    .ReleasePersistableUriPermission(
                        uri,
                        ActivityFlags.GrantReadUriPermission);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine(
                $"Release URI error: {ex.Message}");
        }

        return Task.CompletedTask;
    }
}