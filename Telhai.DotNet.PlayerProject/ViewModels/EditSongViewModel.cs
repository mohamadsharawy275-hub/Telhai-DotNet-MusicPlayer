using Microsoft.Win32;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Threading.Tasks;
using Telhai.DotNet.PlayerProject.Models;
using Telhai.DotNet.PlayerProject.Services;

namespace Telhai.DotNet.PlayerProject.ViewModels;

public class EditSongViewModel : ObservableObject
{
    private readonly ISongCacheService _cache;
    private readonly string _filePath;
    private CachedSongData _data = new CachedSongData();

    public string FilePath => _filePath;

    private string _customTitle = "";
    public string CustomTitle { get => _customTitle; set => SetProperty(ref _customTitle, value); }

    public string TrackName => _data.Metadata?.TrackName ?? "";
    public string ArtistName => _data.Metadata?.ArtistName ?? "";
    public string AlbumName => _data.Metadata?.AlbumName ?? "";

    // default: show slideshow first image if exists, else API artwork
    private string? _artworkSource;
    public string? ArtworkSource { get => _artworkSource; set => SetProperty(ref _artworkSource, value); }

    public ObservableCollection<string> Images { get; } = new();

    public RelayCommand AddImageCommand { get; }
    public RelayCommand RemoveImageCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }

    public event Action? RequestClose;

    public EditSongViewModel(string filePath, ISongCacheService cache)
    {
        _filePath = filePath;
        _cache = cache;

        AddImageCommand = new RelayCommand(AddImage);
        RemoveImageCommand = new RelayCommand(RemoveSelectedImage, () => SelectedImage != null);
        SaveCommand = new AsyncRelayCommand(SaveAsync);

        _ = LoadAsync();
    }

    private string? _selectedImage;
    public string? SelectedImage
    {
        get => _selectedImage;
        set
        {
            if (!SetProperty(ref _selectedImage, value)) return;
            RemoveImageCommand.RaiseCanExecuteChanged();
        }
    }

    private async Task LoadAsync()
    {
        var cached = await _cache.GetAsync(_filePath);
        _data = cached ?? new CachedSongData();

        CustomTitle = _data.CustomTitle ?? "";

        Images.Clear();
        foreach (var img in _data.Images)
            Images.Add(img);

        ArtworkSource = Images.Count > 0 ? Images[0] : _data.Metadata?.ArtworkUrl;
        OnPropertyChanged(nameof(TrackName));
        OnPropertyChanged(nameof(ArtistName));
        OnPropertyChanged(nameof(AlbumName));
    }

    private void AddImage()
    {
        var ofd = new OpenFileDialog
        {
            Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp",
            Multiselect = true
        };

        if (ofd.ShowDialog() == true)
        {
            foreach (var f in ofd.FileNames)
                Images.Add(f);

            if (Images.Count > 0)
                ArtworkSource = Images[0];
        }
    }

    private void RemoveSelectedImage()
    {
        if (SelectedImage == null) return;
        Images.Remove(SelectedImage);
        SelectedImage = null;
        ArtworkSource = Images.Count > 0 ? Images[0] : _data.Metadata?.ArtworkUrl;
    }

    private async Task SaveAsync()
    {
        _data.CustomTitle = string.IsNullOrWhiteSpace(CustomTitle) ? null : CustomTitle.Trim();
        _data.Images = new System.Collections.Generic.List<string>(Images);

        await _cache.SaveAsync(_filePath, _data);
        RequestClose?.Invoke();
    }
}
