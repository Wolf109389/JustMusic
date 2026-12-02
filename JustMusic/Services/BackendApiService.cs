using System.Net.Http.Json;
using JustMusic.Models;

namespace JustMusic.Services;

public class BackendApiService
{
    private readonly HttpClient _httpClient;

    private static readonly string BaseUrl = DeviceInfo.Platform == DevicePlatform.Android
        ? "http://10.0.2.2:5000/api"
        : "http://127.0.0.1:5000/api";

    public BackendApiService()
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(BaseUrl)
        };
    }

    public async Task<List<BackendTrackDto>> GetAllTracksAsync()
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<List<BackendTrackDto>>("/api/tracks");
            return response ?? new List<BackendTrackDto>();
        }
        catch
        {
            return new List<BackendTrackDto>();
        }
    }

    public async Task<List<BackendTrackDto>> GetTracksByAlbumAsync(int albumId)
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<List<BackendTrackDto>>($"/api/albums/{albumId}/tracks");
            return response ?? new List<BackendTrackDto>();
        }
        catch
        {
            return new List<BackendTrackDto>();
        }
    }

    public async Task<List<BackendTrackDto>> GetTracksByPlaylistAsync(int playlistId)
    {
        try
        {
            var response = await _httpClient.GetFromJsonAsync<List<BackendTrackDto>>($"/api/playlists/{playlistId}/tracks");
            return response ?? new List<BackendTrackDto>();
        }
        catch
        {
            return new List<BackendTrackDto>();
        }
    }
}