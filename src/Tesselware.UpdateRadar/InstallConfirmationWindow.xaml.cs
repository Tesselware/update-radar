using System.Windows;
using Tesselware.UpdateRadar.Core.Models;

namespace Tesselware.UpdateRadar;

public partial class InstallConfirmationWindow : Window
{
    public InstallConfirmationWindow(UpdateCandidate update)
    {
        InitializeComponent();
        DataContext = update;
    }

    public bool Confirmed { get; private set; }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (ConfirmationCheck.IsChecked != true)
        {
            ValidationText.Visibility = Visibility.Visible;
            ConfirmationCheck.Focus();
            return;
        }

        Confirmed = true;
        DialogResult = true;
    }
}
