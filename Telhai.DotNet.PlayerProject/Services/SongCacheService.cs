using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Telhai.DotNet.PlayerProject.Models;

namespace Telhai.DotNet.PlayerProject.Services;

public class SongCacheService : ISongCacheService
{
    private readonly string _cacheFile;
    private readonly SemaphoreSlim _gate = new SemaphoreSlim(1,1);
    private Dictionary<string, CachedSongData>? _cache;

    public SongCacheService(string? cacheFilePath = null)
    {
        _cacheFile = cacheFilePath ?? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "song_cache.json");
    }

    public async Task<CachedSongData?> GetAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            return _cache!.TryGetValue(filePath, out var data) ? data : null;
        }
        finally { _gate.Release(); }
    }

    public async Task SaveAsync(string filePath, CachedSongData data)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return;
        await _gate.WaitAsync();
        try
        {
            await EnsureLoadedAsync();
            _cache![filePath] = data;
            var json = JsonSerializer.Serialize(_cache, new JsonSerializerOptions { WriteIndented = true });
            await File.WriteAllTextAsync(_cacheFile, json);
        }
        finally { _gate.Release(); }
    }

    private async Task EnsureLoadedAsync()
    {
        if (_cache != null) return;
        if (!File.Exists(_cacheFile))
        {
            _cache = new Dictionary<string, CachedSongData>(StringComparer.OrdinalIgnoreCase);
            return;
        }

        try
        {
            var json = await File.ReadAllTextAsync(_cacheFile);
            _cache = JsonSerializer.Deserialize<Dictionary<string, CachedSongData>>(json)
                     ?? new Dictionary<string, CachedSongData>(StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            // If file corrupted, start fresh
            _cache = new Dictionary<string, CachedSongData>(StringComparer.OrdinalIgnoreCase);
        }
    }
}
