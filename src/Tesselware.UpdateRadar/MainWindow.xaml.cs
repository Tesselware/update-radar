using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Input;
using System.Windows.Threading;
using Tesselware.UpdateRadar.Core.Persistence;
using Tesselware.UpdateRadar.Core.Services;
using Tesselware.UpdateRadar.ViewModels;
using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using MessageBox = System.Windows.MessageBox;

namespace Tesselware.UpdateRadar;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x5744;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint WmHotkey = 0x0312;
    private const uint VirtualKeyU = 0x55;
    private readonly DispatcherTimer _autoScanTimer;
    private readonly TrayNotificationService _notifications;
    private HwndSource? _windowSource;
    private DateTimeOffset _nextAutoScanAt = DateTimeOffset.MaxValue;
    private bool _hotkeyRegistered;

    public MainViewModel ViewModel { get; } = new(
        new WingetUpdateScanner(),
        new WingetUpdateInstaller(),
        new JsonStateStore());

    public MainWindow()
    {
        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.SectionChanged += ViewModel_SectionChanged;
        ViewModel.ProfileChanged += ViewModel_ProfileChanged;
        ViewModel.FocusSearchRequested += (_, _) => FocusSearch();
        ViewModel.InstallPreviewRequested += ViewModel_InstallPreviewRequested;
        ViewModel.NotificationRequested += ViewModel_NotificationRequested;
        _notifications = new TrayNotificationService();
        _autoScanTimer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _autoScanTimer.Tick += AutoScanTimer_Tick;
        Loaded += MainWindow_Loaded;
        SourceInitialized += MainWindow_SourceInitialized;
        Closed += MainWindow_Closed;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        Loaded -= MainWindow_Loaded;
        await ViewModel.InitializeAsync();
        if (ViewModel.IsFirstRun)
        {
            var onboarding = new FirstRunWindow { Owner = this };
            onboarding.ShowDialog();
            await ViewModel.CompleteOnboardingAsync();
            if (onboarding.OpenSettingsAfterLaunch)
            {
                ViewModel.SelectSectionCommand.Execute("Настройки");
            }
        }
        ConfigureAutoScanTimer();
        ConfigureHotkey();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _windowSource = PresentationSource.FromVisual(this) as HwndSource;
        _windowSource?.AddHook(WindowMessageHook);
        ConfigureHotkey();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _autoScanTimer.Stop();
        UnregisterHotkey();
        _windowSource?.RemoveHook(WindowMessageHook);
        _notifications.Dispose();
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

    private void ViewModel_ProfileChanged(object? sender, EventArgs e)
    {
        var app = (App)Application.Current;
        app.SetTheme(ViewModel.ThemeChoice.Equals("Dark", StringComparison.OrdinalIgnoreCase));
        app.SetLanguage(ViewModel.LocaleChoice);
        _notifications.Enabled = ViewModel.NotificationsEnabled;
        ConfigureAutoScanTimer();
        ConfigureHotkey();
    }

    private async void ViewModel_InstallPreviewRequested(object? sender, InstallPreviewEventArgs e)
    {
        var dialog = new InstallConfirmationWindow(e.Update) { Owner = this };
        if (dialog.ShowDialog() == true && dialog.Confirmed)
        {
            await ViewModel.ConfirmAndInstallAsync(e.Update);
        }
    }

    private void ViewModel_NotificationRequested(object? sender, AppNotification notification)
    {
        _notifications.Enabled = ViewModel.NotificationsEnabled;
        _notifications.Show(notification.Title, notification.Message);
    }

    private void Language_Click(object sender, RoutedEventArgs e)
    {
        ViewModel.LocaleChoice = ViewModel.LocaleChoice.Equals("ru-RU", StringComparison.OrdinalIgnoreCase) ? "en-US" : "ru-RU";
        _ = ViewModel.SaveSettingsAsync();
        if (sender is Button button)
        {
            button.Content = ViewModel.LocaleChoice.Equals("ru-RU", StringComparison.OrdinalIgnoreCase) ? "RU" : "EN";
        }
    }

    private void Help_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            "Tesselware Update Radar\n\nПроверка обновлений выполняется через WinGet. Установка показывает preview и требует явного подтверждения. Отмена доступна во время текущего процесса.",
            "Tesselware Labs",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void FocusSearch()
    {
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    private void ConfigureAutoScanTimer()
    {
        _autoScanTimer.Stop();
        _nextAutoScanAt = ViewModel.AutoScanEnabled
            ? DateTimeOffset.Now.AddMinutes(Math.Clamp(ViewModel.AutoScanMinutes, 5, 1440))
            : DateTimeOffset.MaxValue;
        if (ViewModel.AutoScanEnabled)
        {
            _autoScanTimer.Start();
        }
    }

    private async void AutoScanTimer_Tick(object? sender, EventArgs e)
    {
        if (!ViewModel.AutoScanEnabled || DateTimeOffset.Now < _nextAutoScanAt)
        {
            return;
        }

        await ViewModel.MaybeAutoScanAsync();
        _nextAutoScanAt = DateTimeOffset.Now.AddMinutes(Math.Clamp(ViewModel.AutoScanMinutes, 5, 1440));
    }

    private void ConfigureHotkey()
    {
        if (_windowSource is null || !ViewModel.GlobalHotkeyEnabled)
        {
            UnregisterHotkey();
            return;
        }

        if (_hotkeyRegistered)
        {
            return;
        }

        _hotkeyRegistered = RegisterHotKey(_windowSource.Handle, HotkeyId, ModControl | ModAlt, VirtualKeyU);
        if (!_hotkeyRegistered && ViewModel.GlobalHotkeyEnabled)
        {
            // The shortcut may already belong to another application. The rest of the app remains usable.
            _ = Dispatcher.BeginInvoke(() => ViewModel.StatusTextForSystem("Горячая клавиша занята другим приложением"));
        }
    }

    private void UnregisterHotkey()
    {
        if (_windowSource is not null && _hotkeyRegistered)
        {
            UnregisterHotKey(_windowSource.Handle, HotkeyId);
            _hotkeyRegistered = false;
        }
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (message == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
            _ = ViewModel.ScanAsync();
            handled = true;
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
