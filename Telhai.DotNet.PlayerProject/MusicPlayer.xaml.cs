using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using Telhai.DotNet.PlayerProject.Services;
using Telhai.DotNet.PlayerProject.ViewModels;

namespace Telhai.DotNet.PlayerProject;

public partial class MusicPlayer : Window
{
    private readonly MainViewModel _vm;
    private readonly ISongCacheService _cache;

    public MusicPlayer()
    {
        InitializeComponent();

        _cache = new SongCacheService();
        _vm = new MainViewModel(new AudioPlayerService(), new iTunesMetadataService(), _cache);
        DataContext = _vm;

        _vm.RequestEditWindow += track =>
        {
            var win = new EditSongWindow(track.FilePath, _cache)
            {
                Owner = this
            };
            win.ShowDialog();
            // After edit, refresh UI from cache
            _ = _vm.PlaySelectedAsync();
        };
    }

    private void LstLibrary_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (_vm.PlaySelectedCommand.CanExecute(null))
            _vm.PlaySelectedCommand.Execute(null);
    }

    private void Slider_DragStarted(object sender, MouseButtonEventArgs e)
    {
        _vm.SetDragging(true);
    }

    private void Slider_DragCompleted(object sender, MouseButtonEventArgs e)
    {
        _vm.SetDragging(false);
        _vm.SeekTo(_vm.ProgressValue);
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        var settingsWin = new Settings();
        settingsWin.OnScanCompleted += SettingsWin_OnScanCompleted;
        settingsWin.Owner = this;
        settingsWin.ShowDialog();
    }

    private void SettingsWin_OnScanCompleted(List<MusicTrack> newTracks)
    {
        _vm.AddTracks(newTracks);
    }
}
