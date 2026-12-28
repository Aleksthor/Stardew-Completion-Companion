using System.Windows;
using System.Windows.Controls;

namespace StardewTracker;

/// <summary>Asks for the name of a saved game.</summary>
public partial class NameDialog : Window
{
    private NameDialog(string title, string name)
    {
        InitializeComponent();
        Title = title;
        NameBox.Text = name;
        NameBox.SelectAll();
        NameBox.Focus();
    }

    /// <summary>Returns the name, or null when it was cancelled.</summary>
    public static string? Ask(Window owner, string title, string name)
    {
        var dialog = new NameDialog(title, name) { Owner = owner };
        return dialog.ShowDialog() == true ? dialog.NameBox.Text.Trim() : null;
    }

    private void OnNameChanged(object sender, TextChangedEventArgs e) =>
        OkButton.IsEnabled = !string.IsNullOrWhiteSpace(NameBox.Text);

    private void OnOk(object sender, RoutedEventArgs e) => DialogResult = true;
}
