using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JustMusic.Models;
using JustMusic.Services;
using System.Collections.ObjectModel;

namespace JustMusic.ViewModels;

public partial class PlayListViewModel : ObservableObject
{
    private Song? _currentSong;

    public event Action<Song>? SongPlayRequested;
    public event Action? SongPauseRequested;
    public event Action? SongResumeRequested;
    public event Action? SongStopRequested;

    public ObservableCollection<Song> Songs { get; } = [];
    private readonly MusicLibraryService _musicLibraryService;
    private readonly MusicImportService _musicImportService;


    private bool _songsLoaded;

    public PlayListViewModel(MusicLibraryService musicLibraryService, MusicImportService musicImportService )
    {
        _musicLibraryService = musicLibraryService;
        _musicImportService = musicImportService;
    }

    public async Task LoadSongsAsync()
    {
        if (_songsLoaded)
            return;

        var songs = await _musicLibraryService.LoadSongsAsync();

        Songs.Clear();

        foreach (var song in songs)
        {
            Songs.Add(song);
        }

        _songsLoaded = true;
    }

    [RelayCommand]
    private void PlaySong(Song song)
    {
        if (song == null)
            return;

        if (_currentSong == song)
        {
            if (song.IsPlaying)
            {
                song.IsPlaying = false;
                SongPauseRequested?.Invoke();
            }
            else
            {
                song.IsPlaying = true;
                SongResumeRequested?.Invoke();
            }
            return;
        }

        if (_currentSong != null)
            _currentSong.IsPlaying = false; 

        _currentSong = song;
        _currentSong.IsPlaying = true;

        SongPlayRequested?.Invoke(song);
    }

    [ObservableProperty]
    bool isAddMusicMenuVisible = false;

    [RelayCommand]
    private void ToggleAddMusicMenu()
    {
        IsAddMusicMenuVisible = !IsAddMusicMenuVisible;
    }

    [RelayCommand]
    private async Task CopyMusicFilesAsync()
    {
        IsAddMusicMenuVisible = false;

        var batch = new List<Song>(5);

        await foreach (var song in _musicImportService.PickAndCopyMusicAsync())
        {
            batch.Add(song);

            if (batch.Count < 5)
                continue;

            foreach (var item in batch)
            {
                Songs.Add(item);
            }

            batch.Clear();

            await Task.Yield();
        }

        foreach (var item in batch)
        {
            Songs.Add(item);
        }
    }

    [RelayCommand]
    private async Task AddExternalFilesAsync()
    {
        IsAddMusicMenuVisible = false;

        var addedSongs =
            await _musicImportService.AddExternalFilesAsync();

        foreach (var song in addedSongs)
        {
            Songs.Add(song);
        }
    }
    public void OnSongEnded()
    {
        if (_currentSong == null)
            return;

        var currentIndex = Songs.IndexOf(_currentSong);

        _currentSong.IsPlaying = false;

        //if (AutoNextPlay !== true)
        //    _currentSong = null;
        if (currentIndex >= 0 &&
        currentIndex < Songs.Count - 1)
        {
            var nextSong = Songs[currentIndex + 1];

            _currentSong = nextSong;
            _currentSong.IsPlaying = true;

            SongPlayRequested?.Invoke(nextSong);
        }
        else
        {
            _currentSong = null;
        }

    }

    [RelayCommand]
    private async Task DeleteSongAsync(Song song)
    {
        if (song == null)
            return;

        if (_currentSong == song)
        {
            SongStopRequested?.Invoke();

            song.IsPlaying = false;
            _currentSong = null;

            await Task.Delay(100);
        }

        bool deleted =
            await _musicLibraryService.DeleteSongAsync(song);

        if (deleted)
            Songs.Remove(song);
    }
}