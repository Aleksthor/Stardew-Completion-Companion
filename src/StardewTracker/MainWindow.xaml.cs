using System.Windows;
using StardewTracker.Core;

namespace StardewTracker;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new Tracker(ItemCatalog.Load(), new ProgressStore(ProgressStore.DefaultPath));
    }
}
