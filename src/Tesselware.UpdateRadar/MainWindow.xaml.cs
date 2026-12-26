using System.Windows;
using System.Windows.Controls;
using Tesselware.UpdateRadar.Core.Services;
using Tesselware.UpdateRadar.ViewModels;

namespace Tesselware.UpdateRadar;

public partial class MainWindow : Window
{
    public MainViewModel ViewModel { get; } = new(new WingetUpdateScanner());

    public MainWindow()
    {
        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.SectionChanged += ViewModel_SectionChanged;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= MainWindow_Loaded;
        await ViewModel.InitializeAsync();
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string section)
        {
            ViewModel.SelectSectionCommand.Execute(section);
        }
    }

    private void ViewModel_SectionChanged(object? sender, EventArgs e)
    {
        foreach (var button in RadarNavigation.Children.OfType<Button>())
        {
            button.Style = button.Tag is string section && section.Equals(ViewModel.ActiveSection, StringComparison.Ordinal)
                ? (Style)FindResource("NavButtonSelectedStyle")
                : (Style)FindResource("NavButtonStyle");
        }
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        ((App)Application.Current).ToggleTheme();
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        app.SetLanguage("en-US");
        if (sender is Button button)
        {
            button.Content = "EN";
            button.ToolTip = "Interface language";
            button.Click -= Language_Click;
            button.Click += Language_RestoreRussian;
        }
    }

    private void Language_RestoreRussian(object sender, RoutedEventArgs e)
    {
        var app = (App)Application.Current;
        app.SetLanguage("ru-RU");
        if (sender is Button button)
        {
            button.Content = "RU";
            button.ToolTip = "Язык интерфейса";
            button.Click -= Language_RestoreRussian;
            button.Click += Language_Click;
        }
    }

    private void Help_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show("Tesselware Update Radar\n\nБезопасный режим просмотра обновлений через WinGet. Установка пакетов в MVP отключена.", "Tesselware Labs", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
