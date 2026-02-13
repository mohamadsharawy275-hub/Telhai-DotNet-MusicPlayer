using System.Windows;
using Telhai.DotNet.PlayerProject.Services;
using Telhai.DotNet.PlayerProject.ViewModels;

namespace Telhai.DotNet.PlayerProject;

public partial class EditSongWindow : Window
{
    public EditSongWindow(string filePath, ISongCacheService cache)
    {
        InitializeComponent();
        var vm = new EditSongViewModel(filePath, cache);
        DataContext = vm;
        vm.RequestClose += () => this.Close();
    }
}
