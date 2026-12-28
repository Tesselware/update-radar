using System.Windows;

namespace Tesselware.UpdateRadar;

public partial class FirstRunWindow : Window
{
    public FirstRunWindow()
    {
        InitializeComponent();
    }

    public bool OpenSettingsAfterLaunch => OpenSettingsCheck.IsChecked == true;

    private void Start_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }
}
