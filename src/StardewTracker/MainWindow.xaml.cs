using System.Windows;
using Microsoft.Win32;
using StardewTracker.Core;

namespace StardewTracker;

public partial class MainWindow : Window
{
    private readonly Tracker _tracker;

    public MainWindow()
    {
        InitializeComponent();
        ItemIcons.FindGame();
        _tracker = new Tracker(ItemCatalog.Load(), new ProgressStore(ProgressStore.DefaultPath));
        ShowTracker();
    }

    private void ShowTracker()
    {
        // Clearing it first makes every box ask for its icon again.
        DataContext = null;
        DataContext = _tracker;
        IconsBar.Visibility = ItemIcons.AreLoaded ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnPickGameFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder Stardew Valley is installed in" };
        if (dialog.ShowDialog(this) != true)
            return;

        if (ItemIcons.UseFolder(dialog.FolderName))
            ShowTracker();
        else
            IconsText.Text = @"There are no readable icons in that folder. Pick the one that has Content\Maps inside it.";
    }
}
