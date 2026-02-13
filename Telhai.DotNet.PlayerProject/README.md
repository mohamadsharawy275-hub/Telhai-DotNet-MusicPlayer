# Telhai.DotNet.PlayerProject – Submission Ready

## What was implemented
- Local MP3 playback (double click / Play)
- Single click shows local title + full file path
- Async iTunes Search API metadata fetch (non-blocking UI)
- CancellationToken: cancels previous API request when switching songs
- Metadata shown in UI: Track, Artist, Album, Cover
- Default cover image (when missing)
- JSON cache (`song_cache.json`) for metadata + per-song edits
- Edit window (MVVM) per song:
  - Edit custom title
  - Add/remove multiple images for slideshow
  - Save back to JSON
- During playback: if custom images exist -> slideshow loop every 3 seconds; else -> API artwork

## Files
- `library.json` – list of local songs (Title + FilePath)
- `song_cache.json` – cached metadata and user edits per song

## Git workflow for assignment
1. Create repo, push initial commit.
2. Work in feature branches and merge into `main`:
   - `feature/itunes-metadata-async`
   - `feature/json-cache`
   - `feature/edit-song-mvvm`

## Demo video checklist
1. Open main window.
2. Select song (single click) -> see title + path.
3. Play song -> metadata loads async.
4. Click **Edit** -> change title + add/remove images -> Save.
5. Play again -> uses JSON cache + slideshow.
