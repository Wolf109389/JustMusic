using SQLite;
using JustMusic.Models;

namespace JustMusic.Data;

public class AppData
{
    private SQLiteAsyncConnection? _database;

    private async Task InitAsync()
    {
        if (_database != null)
            return;

        string dbPath = Path.Combine(
            FileSystem.AppDataDirectory,
            "justmusic.db3");

        _database = new SQLiteAsyncConnection(dbPath);

        await _database.CreateTableAsync<Song>();
    }

    public async Task<List<Song>> GetSongsAsync()
    {
        await InitAsync();

        return await _database!
            .Table<Song>()
            .ToListAsync();
    }

    public async Task<Song?> GetSongByPathAsync(string filePath)
    {
        await InitAsync();

        return await _database!
            .Table<Song>()
            .Where(song => song.FilePath == filePath)
            .FirstOrDefaultAsync();
    }

    public async Task<Song?> GetSongByExternalReferenceAsync(
    string reference)
    {
        await InitAsync();

        return await _database!
            .Table<Song>()
            .Where(song =>
                song.ExternalReference == reference)
            .FirstOrDefaultAsync();
    }

    public async Task<Song?> GetSongAsync(int id)
    {
        await InitAsync();

        return await _database!
            .Table<Song>()
            .Where(song => song.Id == id)
            .FirstOrDefaultAsync();
    }

    public async Task AddSongAsync(Song song)
    {
        await InitAsync();

        await _database!.InsertAsync(song);
    }

    public async Task UpdateSongAsync(Song song)
    {
        await InitAsync();

        await _database!.UpdateAsync(song);
    }

    public async Task DeleteSongAsync(Song song)
    {
        await InitAsync();

        await _database!.DeleteAsync(song);
    }

    public async Task DeleteSongAsync(int id)
    {
        await InitAsync();

        await _database!.DeleteAsync<Song>(id);
    }
}