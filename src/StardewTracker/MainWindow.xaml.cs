using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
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
        Junimos.Show(JunimoLook.LoadAll());
    }

    private void OnSceneryMenu(object sender, RoutedEventArgs e)
    {
        PaintedSceneItem.IsEnabled = Scenery.HasOwnPicture(_model.Tracker.OpenPage.Title);
        SceneryMenu.PlacementTarget = (UIElement)sender;
        SceneryMenu.IsOpen = true;
    }

    private void OnPictureForThisTab(object sender, RoutedEventArgs e) => PickPicture([_model.Tracker.OpenPage]);

    private void OnPictureForEveryTab(object sender, RoutedEventArgs e) => PickPicture(_model.Tracker.Pages);

    private void OnPaintedScene(object sender, RoutedEventArgs e) =>
        TryChangeScenery(() => Scenery.UsePaintedScene(_model.Tracker.OpenPage.Title));

    private void PickPicture(IReadOnlyList<Core.Page> pages)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose a picture, such as a screenshot from the game",
            Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff|All files|*.*",
        };
        if (Directory.Exists(Scenery.GameScreenshots))
            dialog.InitialDirectory = Scenery.GameScreenshots;
        if (dialog.ShowDialog(this) != true)
            return;

        TryChangeScenery(() =>
        {
            foreach (var page in pages)
                Scenery.UseOwnPicture(page.Title, dialog.FileName);
        });
    }

    private void TryChangeScenery(Action change)
    {
        try
        {
            change();
        }
        catch (Exception error) when (Scenery.IsPictureError(error))
        {
            MessageBox.Show(this, $"That picture couldn't be used: {error.Message}", Title, MessageBoxButton.OK,
                MessageBoxImage.Error);
        }

        BindingOperations.GetBindingExpression(Scene, Image.SourceProperty)?.UpdateTarget();
    }

    private void OnPickGameFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose the folder Stardew Valley is installed in" };
        if (dialog.ShowDialog(this) != true)
            return;

        if (ItemIcons.UseFolder(dialog.FolderName))
        {
            Scenery.Reload();
            ShowModel();
        }
        else
        {
            IconsText.Text = @"There are no readable icons in that folder. Pick the one that has Content\Maps inside it.";
        }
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

    private void OnPageClicked(object sender, RoutedEventArgs e)
    {
        ClearSearch();
        _model.CloseBundle();
    }

    private void OnOpenBundle(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: PartGroup bundle })
            _model.OpenBundle(bundle);
    }

    private void OnCloseBundle(object sender, RoutedEventArgs e) => _model.CloseBundle();

    private void OnClearSearch(object sender, RoutedEventArgs e)
    {
        ClearSearch();
        SearchBar.Focus();
    }

    private void OnSearchKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            ClearSearch();
    }

    private void ClearSearch()
    {
        // The search waits for a pause in the typing, so set both to have it gone right away.
        SearchBar.Clear();
        _model.SearchText = "";
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
        {
            SearchBar.Focus();
            SearchBar.SelectAll();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape && _model.Bundle is not null)
        {
            _model.CloseBundle();
            e.Handled = true;
        }

        base.OnPreviewKeyDown(e);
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
