using System.Collections.Generic;

namespace Telhai.DotNet.PlayerProject.Models;

public class CachedSongData
{
    // Data fetched from iTunes API
    public SongMetadata? Metadata { get; set; }

    // User edits (per-song)
    public string? CustomTitle { get; set; }

    // User-managed images (local paths)
    public List<string> Images { get; set; } = new();
}
