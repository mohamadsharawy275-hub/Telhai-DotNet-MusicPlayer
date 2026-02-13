using System.Threading.Tasks;
using Telhai.DotNet.PlayerProject.Models;

namespace Telhai.DotNet.PlayerProject.Services;

public interface ISongCacheService
{
    Task<CachedSongData?> GetAsync(string filePath);
    Task SaveAsync(string filePath, CachedSongData data);
}
