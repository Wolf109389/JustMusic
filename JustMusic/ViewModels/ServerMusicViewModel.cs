using System.Collections.ObjectModel;
using System.Windows.Input;
using JustMusic.Models;
using JustMusic.Services;

namespace JustMusic.ViewModels;

public class ServerMusicViewModel : BindableObject
{
    private readonly BackendApiService _apiService;
    private readonly MusicLibraryService _libraryService;
    private readonly PlayListViewModel _playListViewModel; // підключаємо спільний ViewModel
    private bool _isLoading;

    public ObservableCollection<BackendTrackDto> ServerTracks { get; set; } = new();

    public bool IsLoading
    {
        get => _isLoading;
        set
        {
            _isLoading = value;
            OnPropertyChanged();
        }
    }

    public ICommand LoadAllTracksCommand { get; }
    public ICommand LoadAlbumTracksCommand { get; }
    public ICommand LoadPlaylistTracksCommand { get; }
    public ICommand StreamTrackCommand { get; }
    public ICommand DownloadTrackCommand { get; }

    public ServerMusicViewModel(
        BackendApiService apiService,
        MusicLibraryService libraryService,
        PlayListViewModel playListViewModel)
    {
        _apiService = apiService;
        _libraryService = libraryService;
        _playListViewModel = playListViewModel;

        LoadAllTracksCommand = new Command(async () => await LoadTracksAsync());
        LoadAlbumTracksCommand = new Command(async () => await LoadTracksByAlbumAsync(1));
        LoadPlaylistTracksCommand = new Command(async () => await LoadTracksByPlaylistAsync(1));
        StreamTrackCommand = new Command<BackendTrackDto>(OnStreamTrack);
        DownloadTrackCommand = new Command<BackendTrackDto>(async (t) => await DownloadToCacheAsync(t));

        MainThread.BeginInvokeOnMainThread(async () => await LoadTracksAsync());
    }

    private async Task LoadTracksAsync()
    {
        if (IsLoading) return;
        IsLoading = true;

        var tracks = await _apiService.GetAllTracksAsync();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ServerTracks.Clear();
            foreach (var t in tracks)
            {
                ServerTracks.Add(t);
            }
            IsLoading = false;
        });
    }

    private async Task LoadTracksByAlbumAsync(int albumId)
    {
        if (IsLoading) return;
        IsLoading = true;

        var tracks = await _apiService.GetTracksByAlbumAsync(albumId);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ServerTracks.Clear();
            foreach (var t in tracks)
            {
                ServerTracks.Add(t);
            }
            IsLoading = false;
        });
    }

    private async Task LoadTracksByPlaylistAsync(int playlistId)
    {
        if (IsLoading) return;
        IsLoading = true;

        var tracks = await _apiService.GetTracksByPlaylistAsync(playlistId);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            ServerTracks.Clear();
            foreach (var t in tracks)
            {
                ServerTracks.Add(t);
            }
            IsLoading = false;
        });
    }

    private async void OnStreamTrack(BackendTrackDto track)
    {
        if (track == null)
            return;

        try
        {
            string baseUrl =
                DeviceInfo.Platform == DevicePlatform.Android
                    ? "http://10.0.2.2:5000"
                    : "http://127.0.0.1:5000";

            string audioUrl =
                $"{baseUrl}/api/tracks/{track.Id}/audio";

            var songToPlay = new Song
            {
                Title = track.Title,

                Duration =
                    TimeSpan.FromSeconds(track.Duration),

                FilePath = audioUrl,

                SourceType = SongSourceType.Server
            };

            await MainThread.InvokeOnMainThreadAsync(async () =>
            {
                await Shell.Current.GoToAsync("//PlayListPage");

                _playListViewModel
                    .PlaySongCommand
                    .Execute(songToPlay);
            });
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(
                "Помилка запуску",
                ex.Message,
                "OK");
        }
    }

    private async Task DownloadToCacheAsync(BackendTrackDto track)
    {
        if (track == null) return;
        IsLoading = true;

        try
        {
            string baseUrl = DeviceInfo.Platform == DevicePlatform.Android
                ? "http://10.0.2.2:5000"
                : "http://127.0.0.1:5000";

            string audioUrl = $"{baseUrl}/api/tracks/{track.Id}/audio";

            string extension = Path.GetExtension(track.FilePath) ?? ".mp3";
            string localPath = Path.Combine(FileSystem.AppDataDirectory, $"{track.Id}_{track.Title}{extension}");

            if (!File.Exists(localPath))
            {
                using var client = new HttpClient();
                var audioBytes = await client.GetByteArrayAsync(audioUrl);
                await File.WriteAllBytesAsync(localPath, audioBytes);
            }

            var cachedSong = new Song
            {
                Title = track.Title,
                Duration = TimeSpan.FromSeconds(track.Duration),
                FilePath = localPath,
                SourceType = SongSourceType.LocalCopy
            };

            // Додаємо трек у список та оновлюємо локальну базу/стан
            _playListViewModel.Songs.Add(cachedSong);

            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlertAsync("Успіх", $"Трек '{track.Title}' завантажено у плейліст!", "OK");
            }
        }
        catch (Exception ex)
        {
            if (Shell.Current != null)
            {
                await Shell.Current.DisplayAlertAsync("Помилка", $"Не вдалося завантажити: {ex.Message}", "OK");
            }
        }
        finally
        {
            IsLoading = false;
        }
    }
}