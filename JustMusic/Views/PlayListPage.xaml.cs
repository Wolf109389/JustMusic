using CommunityToolkit.Maui.Views;
using JustMusic.Models;
using JustMusic.Services;
using JustMusic.ViewModels;
using System.Diagnostics;
using CommunityToolkit.Maui.Core;

namespace JustMusic.Views;

public partial class PlayListPage : ContentPage
{
    private readonly PlayListViewModel _viewModel;  

    private readonly IExternalMusicService _externalMusicService;

    public PlayListPage(
        PlayListViewModel vm,
        IExternalMusicService externalMusicService)
    {
        InitializeComponent();
        _viewModel = vm;
        _externalMusicService = externalMusicService;

        BindingContext = _viewModel;

        vm.SongPlayRequested += OnSongPlayRequested;
        vm.SongPauseRequested += OnSongPauseRequested;
        vm.SongResumeRequested += OnSongResumeRequested;
        vm.SongStopRequested += OnSongStopRequested;
        
        AudioPlayer.MediaFailed += (s, e) =>
        {
            Debug.WriteLine($"[MEDIA ERROR] Помилка відтворення: {e.ErrorMessage}");
        };
    }

    private Stream? _currentExternalStream;
    private int _playRequestId;
    private readonly Stopwatch _playWatch = new();

    private async void OnSongPlayRequested(Song song)
    {
        try
        {
            _playWatch.Restart();

            Debug.WriteLine("PLAY REQUEST");

            switch (song.SourceType)
            {
                case SongSourceType.LocalCopy:
                {
                    AudioPlayer.Source = MediaSource.FromFile(song.FilePath);
                    AudioPlayer.Play();
                    break;
                }

                case SongSourceType.ExternalFile:
                {
#if ANDROID
                    AudioPlayer.Source =
                        MediaSource.FromUri(
                            new Uri(song.ExternalReference));

#elif WINDOWS
    AudioPlayer.Source =
        MediaSource.FromFile(
            song.ExternalReference);

#else
    var stream =
        await _externalMusicService.OpenReadAsync(
            song.ExternalReference);

    if (stream == null)
        return;

    _currentExternalStream = stream;

    AudioPlayer.Source =
        MediaSource.FromStream(stream);

#endif

                    break;
                }
                case SongSourceType.Server:
                {
                    Debug.WriteLine($"[DEBUG] Starting Server Song: {song.Title} -> {song.FilePath}");

                    if (song.FilePath.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                        song.FilePath.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        AudioPlayer.Source = MediaSource.FromUri(song.FilePath);
                    }
                    else
                    {
                        AudioPlayer.Source = MediaSource.FromFile(song.FilePath);
                    }

                    // ОБОВ'ЯЗКОВО викликаємо Play() після призначення джерела
                    AudioPlayer.Play();

                    Debug.WriteLine($"[DEBUG] Play() called for {song.Title}");
                    break;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Playback error: {ex.Message}");
        }
    }

    private void OnSongPauseRequested()
    {
        AudioPlayer.Pause();
    }

    private void OnSongResumeRequested()
    {
        AudioPlayer.Play();
    }

    private void OnSongStopRequested()
    {
        AudioPlayer.Stop();
        AudioPlayer.Source = null;

        _currentExternalStream?.Dispose();
        _currentExternalStream = null;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _viewModel.LoadSongsAsync();
    }

    public void AudioPlayer_MediaEnded(object? sender, EventArgs e)
    {
        Dispatcher.Dispatch(() =>
        {
            _viewModel.OnSongEnded();
        });
    }

    private void AudioPlayer_MediaOpened(object? sender, EventArgs e)
    {
        Debug.WriteLine(
            $"MEDIA OPENED: {_playWatch.ElapsedMilliseconds} ms");
    }

    private void AudioPlayer_StateChanged(object? sender, MediaStateChangedEventArgs e)
    {
        Debug.WriteLine(
            $"STATE: {e.PreviousState} -> {e.NewState} | " +
            $"{_playWatch.ElapsedMilliseconds} ms");
    }
}
