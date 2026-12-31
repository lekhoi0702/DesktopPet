using System.Windows;

namespace DesktopPet.App.Windows;

public partial class RenamePetDialog : Window
{
    public string EnteredName => NameTextBox.Text.Trim();

    public RenamePetDialog(string currentName)
    {
        InitializeComponent();
        NameTextBox.Text = currentName;
        Loaded += (_, _) =>
        {
            NameTextBox.Focus();
            NameTextBox.SelectAll();
        };
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameTextBox.Text))
        {
            NameTextBox.Focus();
            return;
        }
        DialogResult = true;
    }
}
