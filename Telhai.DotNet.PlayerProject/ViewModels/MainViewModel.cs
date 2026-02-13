using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using Telhai.DotNet.PlayerProject.Models;
using Telhai.DotNet.PlayerProject.Services;

namespace Telhai.DotNet.PlayerProject.ViewModels;

public class MainViewModel : ObservableObject
{
    private const string LibraryFile = "library.json";

    private readonly IAudioPlayerService _audio;
    private readonly IiTunesMetadataService _itunes;
    private readonly ISongCacheService _cache;

    private readonly DispatcherTimer _progressTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer _slideshowTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };

    private CancellationTokenSource? _metadataCts;
    private bool _isDragging;
    private int _imageIndex;

    public ObservableCollection<MusicTrack> Library { get; } = new();

    private MusicTrack? _selectedSong;
    public MusicTrack? SelectedSong
    {
        get => _selectedSong;
        set
        {
            if (!SetProperty(ref _selectedSong, value)) return;
            _ = ShowSelectedAsync();
            RaiseCommandStates();
        }
    }

    private string _statusText = "Ready";
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }

    private string _nowPlayingTitle = "No Song Selected";
    public string NowPlayingTitle { get => _nowPlayingTitle; set => SetProperty(ref _nowPlayingTitle, value); }

    private string _nowPlayingArtist = "";
    public string NowPlayingArtist { get => _nowPlayingArtist; set => SetProperty(ref _nowPlayingArtist, value); }

    private string _nowPlayingAlbum = "";
    public string NowPlayingAlbum { get => _nowPlayingAlbum; set => SetProperty(ref _nowPlayingAlbum, value); }

    private string _nowPlayingPath = "";
    public string NowPlayingPath { get => _nowPlayingPath; set => SetProperty(ref _nowPlayingPath, value); }

    // This is either a local image path or a URL. Converter in XAML loads it.
    private string? _artworkSource;
    public string? ArtworkSource { get => _artworkSource; set => SetProperty(ref _artworkSource, value); }

    private double _progressMax = 1;
    public double ProgressMax { get => _progressMax; set => SetProperty(ref _progressMax, value); }

    private double _progressValue;
    public double ProgressValue { get => _progressValue; set => SetProperty(ref _progressValue, value); }

    private double _volume = 0.5;
    public double Volume
    {
        get => _volume;
        set
        {
            if (!SetProperty(ref _volume, value)) return;
            _audio.SetVolume(value);
        }
    }

    public RelayCommand AddMp3Command { get; }
    public RelayCommand RemoveCommand { get; }
    public AsyncRelayCommand PlaySelectedCommand { get; }
    public RelayCommand PauseCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand EditCommand { get; }

    public event Action<MusicTrack>? RequestEditWindow;

    public MainViewModel()
        : this(new AudioPlayerService(), new iTunesMetadataService(), new SongCacheService())
    {
    }

    public MainViewModel(IAudioPlayerService audio, IiTunesMetadataService itunes, ISongCacheService cache)
    {
        _audio = audio;
        _itunes = itunes;
        _cache = cache;

        AddMp3Command = new RelayCommand(AddMp3);
        RemoveCommand = new RelayCommand(RemoveSelected, () => SelectedSong != null);
        PlaySelectedCommand = new AsyncRelayCommand(PlaySelectedAsync, () => SelectedSong != null);
        PauseCommand = new RelayCommand(() => { _audio.Pause(); StatusText = "Paused"; });
        StopCommand = new RelayCommand(Stop);
        EditCommand = new RelayCommand(() => { if (SelectedSong != null) RequestEditWindow?.Invoke(SelectedSong); }, () => SelectedSong != null);

        _progressTimer.Tick += (_, _) => UpdateProgress();
        _slideshowTimer.Tick += (_, _) => RotateImage();

        LoadLibrary();
        _audio.SetVolume(Volume);
    }

    public void SetDragging(bool dragging) => _isDragging = dragging;

    public void SeekTo(double seconds)
    {
        _audio.Position = TimeSpan.FromSeconds(seconds);
    }

    public void AddTracks(IEnumerable<MusicTrack> tracks)
    {
        foreach (var t in tracks)
        {
            if (!Library.Any(x => x.FilePath.Equals(t.FilePath, StringComparison.OrdinalIgnoreCase)))
                Library.Add(t);
        }
        SaveLibrary();
    }

    private void AddMp3()
    {
        var ofd = new OpenFileDialog
        {
            Multiselect = true,
            Filter = "MP3 Files|*.mp3"
        };

        if (ofd.ShowDialog() == true)
        {
            foreach (var file in ofd.FileNames)
            {
                Library.Add(new MusicTrack
                {
                    Title = Path.GetFileNameWithoutExtension(file),
                    FilePath = file
                });
            }
            SaveLibrary();
        }
    }

    private void RemoveSelected()
    {
        if (SelectedSong == null) return;
        Library.Remove(SelectedSong);
        SelectedSong = null;
        SaveLibrary();
    }

    private void Stop()
    {
        _metadataCts?.Cancel();
        _audio.Stop();
        _progressTimer.Stop();
        StopSlideshow();
        ProgressValue = 0;
        StatusText = "Stopped";
    }

    private void UpdateProgress()
    {
        var dur = _audio.Duration;
        if (dur.HasValue)
        {
            ProgressMax = Math.Max(1, dur.Value.TotalSeconds);
            if (!_isDragging)
                ProgressValue = _audio.Position.TotalSeconds;
        }
    }

    private async Task ShowSelectedAsync()
    {
        if (SelectedSong == null) return;

        // Single click requirement: show local filename + full path
        NowPlayingTitle = SelectedSong.Title;
        NowPlayingPath = SelectedSong.FilePath;
        NowPlayingArtist = "";
        NowPlayingAlbum = "";
        ArtworkSource = null; // will become default via converter

        // If cached data exists, show it immediately (no API call)
        var cached = await _cache.GetAsync(SelectedSong.FilePath);
        if (cached == null) return;

        ApplyCachedToUi(cached, SelectedSong);
    }

    public async Task PlaySelectedAsync()
    {
        if (SelectedSong == null) return;

        StopSlideshow();

        // Show local info immediately
        NowPlayingTitle = SelectedSong.Title;
        NowPlayingPath = SelectedSong.FilePath;
        NowPlayingArtist = "";
        NowPlayingAlbum = "";
        ArtworkSource = null;

        // Start playing immediately
        _audio.Open(SelectedSong.FilePath);
        _audio.Play();
        StatusText = "Playing";
        _progressTimer.Start();

        // 1) Try JSON cache first
        var cached = await _cache.GetAsync(SelectedSong.FilePath);
        if (cached != null)
        {
            ApplyCachedToUi(cached, SelectedSong);
            StartSlideshowIfNeeded(cached);
            return;
        }

        // 2) Fetch from API (in parallel, without blocking UI)
        _metadataCts?.Cancel();
        _metadataCts = new CancellationTokenSource();
        var ct = _metadataCts.Token;

        try
        {
            var query = BuildQueryFromFileName(SelectedSong.Title);
            var meta = await _itunes.SearchAsync(query, ct);

            if (meta != null)
            {
                var data = new CachedSongData
                {
                    Metadata = meta,
                    CustomTitle = null,
                    Images = new List<string>()
                };

                await _cache.SaveAsync(SelectedSong.FilePath, data);

                ApplyCachedToUi(data, SelectedSong);
                StartSlideshowIfNeeded(data);
            }
            else
            {
                // No result: keep local
                NowPlayingTitle = SelectedSong.Title;
                NowPlayingPath = SelectedSong.FilePath;
            }
        }
        catch (OperationCanceledException)
        {
            // switched song - ignore
        }
        catch
        {
            // Error requirement: show filename without extension + full path
            NowPlayingTitle = SelectedSong.Title;
            NowPlayingPath = SelectedSong.FilePath;
        }
    }

    private void ApplyCachedToUi(CachedSongData cached, MusicTrack song)
    {
        // Title priority: user custom title, then API track name, then local title
        NowPlayingTitle = cached.CustomTitle
                          ?? cached.Metadata?.TrackName
                          ?? song.Title;

        NowPlayingArtist = cached.Metadata?.ArtistName ?? "";
        NowPlayingAlbum = cached.Metadata?.AlbumName ?? "";
        NowPlayingPath = song.FilePath;

        // If user added images, artwork will be slideshow from local images.
        // Else use API artwork url.
        if (cached.Images.Count > 0)
        {
            ArtworkSource = cached.Images[0];
            _imageIndex = 0;
        }
        else
        {
            ArtworkSource = cached.Metadata?.ArtworkUrl; // converter falls back to default
        }
    }

    private void StartSlideshowIfNeeded(CachedSongData cached)
    {
        if (cached.Images.Count <= 0) return;
        _imageIndex = 0;
        _slideshowTimer.Start();
    }

    private void RotateImage()
    {
        if (SelectedSong == null) return;
        _ = RotateImageAsync();
    }

    private async Task RotateImageAsync()
    {
        if (SelectedSong == null) return;
        var cached = await _cache.GetAsync(SelectedSong.FilePath);
        if (cached == null || cached.Images.Count == 0)
        {
            StopSlideshow();
            return;
        }

        _imageIndex = (_imageIndex + 1) % cached.Images.Count;
        ArtworkSource = cached.Images[_imageIndex];
    }

    private void StopSlideshow()
    {
        _slideshowTimer.Stop();
        _imageIndex = 0;
    }

    private static string BuildQueryFromFileName(string nameNoExt)
    {
        var q = nameNoExt.Replace("-", " ").Replace("_", " ");
        q = Regex.Replace(q, @"\s+", " ").Trim();
        return q;
    }

    private void LoadLibrary()
    {
        Library.Clear();
        if (!File.Exists(LibraryFile)) return;

        try
        {
            var json = File.ReadAllText(LibraryFile);
            var list = JsonSerializer.Deserialize<List<MusicTrack>>(json) ?? new List<MusicTrack>();
            foreach (var t in list)
                Library.Add(t);
        }
        catch
        {
            // ignore malformed file
        }
    }

    private void SaveLibrary()
    {
        try
        {
            var json = JsonSerializer.Serialize(Library.ToList(), new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(LibraryFile, json);
        }
        catch
        {
            // ignore
        }
    }

    private void RaiseCommandStates()
    {
        RemoveCommand.RaiseCanExecuteChanged();
        PlaySelectedCommand.RaiseCanExecuteChanged();
        EditCommand.RaiseCanExecuteChanged();
    }
}
