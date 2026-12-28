using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using StardewTracker.Core;

namespace StardewTracker;

public partial class MainWindow : Window
{
    private readonly AppModel _model;

    public MainWindow()
    {
        InitializeComponent();
        ItemIcons.FindGame();
        _model = new AppModel(ItemCatalog.Load(), new SaveLibrary(AppFolder.Path));
        ShowModel();
    }

    private void ShowModel()
    {
        // Clearing it first makes every box ask for its icon again.
        DataContext = null;
        DataContext = _model;
        IconsBar.Visibility = ItemIcons.AreLoaded ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnPickGameFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder Stardew Valley is installed in" };
        if (dialog.ShowDialog(this) != true)
            return;

        if (ItemIcons.UseFolder(dialog.FolderName))
            ShowModel();
        else
            IconsText.Text = @"There are no readable icons in that folder. Pick the one that has Content\Maps inside it.";
    }

    private void OnNewSave(object sender, RoutedEventArgs e)
    {
        if (NameDialog.Ask(this, "New save", $"Save {_model.Saves.Count + 1}") is { } name)
            TryChangeSaves(() => _model.AddSave(name));
    }

    private void OnRenameSave(object sender, RoutedEventArgs e)
    {
        if (NameDialog.Ask(this, "Rename save", _model.CurrentSave.Name) is { } name)
            TryChangeSaves(() => _model.CurrentSave.Rename(name));
    }

    private void OnDeleteSave(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this, $"Delete \"{_model.CurrentSave.Name}\" and everything ticked in it?",
            "Delete save", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer == MessageBoxResult.Yes)
            TryChangeSaves(_model.DeleteCurrentSave);
    }

    private void TryChangeSaves(Action change)
    {
        try
        {
            change();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"That didn't work: {error.Message}", Title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void OnFewer(object sender, RoutedEventArgs e) => ChangeCount(sender, -1);

    private void OnMore(object sender, RoutedEventArgs e) => ChangeCount(sender, 1);

    private static void ChangeCount(object sender, int change)
    {
        if (sender is FrameworkElement { DataContext: Goal goal })
            goal.Have += change;
    }

    // The same scroll area is reused for every tab, so start each one at the top.
    private void OnTabShown(object sender, DependencyPropertyChangedEventArgs e) => ((ScrollViewer)sender).ScrollToTop();
}
