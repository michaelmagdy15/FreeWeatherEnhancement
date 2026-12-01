using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using SkyWeave.App.Models;
using SkyWeave.Core;

namespace SkyWeave.App.Services;

/// <summary>
/// Bounded LRU cache and HTTP fetcher for map &amp; radar tiles (CartoDB / RainViewer).
/// </summary>
public sealed class TileCacheService : IDisposable
{
    private readonly LruCache<string, BitmapImage> _cache = new(capacity: 256);
    private readonly HttpClient _httpClient;

    public TileCacheService()
    {
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        _httpClient.DefaultRequestHeaders.Add("User-Agent", $"SkyWeave/{SkyWeaveVersion.Current}");
    }

    public bool TryGetCached(string url, out BitmapImage? image)
    {
        if (_cache.TryGetValue(url, out var cached))
        {
            image = cached;
            return true;
        }
        image = null;
        return false;
    }

    public async Task<BitmapImage?> GetTileAsync(string url, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        if (_cache.TryGetValue(url, out var cached))
            return cached;

        try
        {
            var bytes = await _httpClient.GetByteArrayAsync(url, ct);
            if (bytes == null || bytes.Length == 0) return null;

            using var ms = new MemoryStream(bytes);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = ms;
            bmp.EndInit();
            bmp.Freeze();

            _cache.TryAdd(url, bmp);
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    public void Clear() => _cache.Clear();

    public void Dispose() => _httpClient.Dispose();
}
