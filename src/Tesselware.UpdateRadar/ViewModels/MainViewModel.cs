using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Tesselware.UpdateRadar.Core.Demo;
using Tesselware.UpdateRadar.Core.Models;
using Tesselware.UpdateRadar.Core.Persistence;
using Tesselware.UpdateRadar.Core.Services;

namespace Tesselware.UpdateRadar.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IUpdateScanner _scanner;
    private readonly IUpdateInstaller _installer;
    private readonly IStateStore _stateStore;
    private readonly ICollectionView _updatesView;
    private AppState _state = new();
    private UserProfile _profile = UserProfile.Default();
    private CancellationTokenSource? _installCancellation;
    private string _searchText = string.Empty;
    private string _selectedSource = "Все источники";
    private string _selectedSeverity = "Любая важность";
    private UpdateRowViewModel? _selectedUpdate;
    private bool _isBusy;
    private bool _isDemoData = true;
    private bool _isInstalling;
    private string _statusText = "Готово к проверке";
    private string _lastScanText = "Ещё не проверяли";
    private string? _errorMessage;
    private string _activeSection = "Обзор";
    private string _sectionTitle = "Центр обновлений Windows";
    private string _sectionDescription = "Сводка доступных обновлений и состояния источников.";
    private string _selectedProfileId = "default";
    private string _profileName = "Основной профиль";
    private string _themeChoice = "Light";
    private string _localeChoice = "ru-RU";
    private bool _autoScanEnabled;
    private int _autoScanMinutes = 60;
    private bool _notificationsEnabled = true;
    private bool _globalHotkeyEnabled;
    private int _activeInstallProgress;
    private string _activeInstallPhase = string.Empty;

    public MainViewModel(IUpdateScanner scanner, IUpdateInstaller? installer = null, IStateStore? stateStore = null)
    {
        _scanner = scanner;
        _installer = installer ?? new WingetUpdateInstaller();
        _stateStore = stateStore ?? new JsonStateStore();
        Updates = new ObservableCollection<UpdateRowViewModel>();
        Sources = new ObservableCollection<string> { "Все источники" };
        Severities = new ObservableCollection<string> { "Любая важность", "Низкая", "Средняя", "Высокая", "Критическая" };
        Profiles = new ObservableCollection<UserProfile>();
        InstallJobs = new ObservableCollection<InstallJobRowViewModel>();
        HistoryItems = new ObservableCollection<HistoryRowViewModel>();
        ThemeChoices = new ObservableCollection<string> { "Light", "Dark" };
        LocaleChoices = new ObservableCollection<string> { "ru-RU", "en-US" };
        _updatesView = CollectionViewSource.GetDefaultView(Updates);
        _updatesView.Filter = FilterUpdate;

        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsBusy && !IsInstalling);
        ClearSearchCommand = new RelayCommand(_ => SearchText = string.Empty);
        SelectSectionCommand = new RelayCommand(parameter => SelectSection(parameter as string));
        InstallSelectedCommand = new RelayCommand(_ => RequestInstall(), _ => SelectedUpdate is not null && !IsInstalling);
        CancelInstallCommand = new RelayCommand(_ => CancelInstall(), _ => IsInstalling);
        ClearHistoryCommand = new AsyncRelayCommand(ClearHistoryAsync, () => HistoryItems.Count > 0);
        SaveSettingsCommand = new AsyncRelayCommand(SaveSettingsAsync);
        CreateProfileCommand = new AsyncRelayCommand(CreateProfileAsync);
        DeleteProfileCommand = new AsyncRelayCommand(DeleteProfileAsync, () => Profiles.Count > 1);
        ToggleThemeCommand = new AsyncRelayCommand(ToggleThemeAsync);
        FocusSearchCommand = new RelayCommand(_ => FocusSearchRequested?.Invoke(this, EventArgs.Empty));
    }

    public ObservableCollection<UpdateRowViewModel> Updates { get; }
    public ObservableCollection<string> Sources { get; }
    public ObservableCollection<string> Severities { get; }
    public ObservableCollection<UserProfile> Profiles { get; }
    public ObservableCollection<InstallJobRowViewModel> InstallJobs { get; }
    public ObservableCollection<HistoryRowViewModel> HistoryItems { get; }
    public ObservableCollection<string> ThemeChoices { get; }
    public ObservableCollection<string> LocaleChoices { get; }
    public ICollectionView UpdatesView => _updatesView;

    public ICommand ScanCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand SelectSectionCommand { get; }
    public ICommand InstallSelectedCommand { get; }
    public ICommand CancelInstallCommand { get; }
    public ICommand ClearHistoryCommand { get; }
    public ICommand SaveSettingsCommand { get; }
    public ICommand CreateProfileCommand { get; }
    public ICommand DeleteProfileCommand { get; }
    public ICommand ToggleThemeCommand { get; }
    public ICommand FocusSearchCommand { get; }

    public event EventHandler? SectionChanged;
    public event EventHandler? ProfileChanged;
    public event EventHandler? FocusSearchRequested;
    public event EventHandler<InstallPreviewEventArgs>? InstallPreviewRequested;
    public event EventHandler<AppNotification>? NotificationRequested;

    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) _updatesView.Refresh(); } }
    public string SelectedSource { get => _selectedSource; set { if (SetProperty(ref _selectedSource, value)) _updatesView.Refresh(); } }
    public string SelectedSeverity { get => _selectedSeverity; set { if (SetProperty(ref _selectedSeverity, value)) _updatesView.Refresh(); } }

    public UpdateRowViewModel? SelectedUpdate
    {
        get => _selectedUpdate;
        set
        {
            if (SetProperty(ref _selectedUpdate, value) && InstallSelectedCommand is RelayCommand command)
                command.RaiseCanExecuteChanged();
        }
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set { if (SetProperty(ref _isBusy, value)) { OnPropertyChanged(nameof(IsNotBusy)); RaiseCommandStates(); } }
    }

    public bool IsNotBusy => !IsBusy;

    public bool IsInstalling
    {
        get => _isInstalling;
        private set { if (SetProperty(ref _isInstalling, value)) { OnPropertyChanged(nameof(CanCancelInstall)); RaiseCommandStates(); } }
    }

    public bool CanCancelInstall => IsInstalling;
    public bool IsDemoData { get => _isDemoData; private set => SetProperty(ref _isDemoData, value); }
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public string LastScanText { get => _lastScanText; private set => SetProperty(ref _lastScanText, value); }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set { if (SetProperty(ref _errorMessage, value)) OnPropertyChanged(nameof(HasError)); }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
    public string ActiveSection { get => _activeSection; private set => SetProperty(ref _activeSection, value); }
    public string SectionTitle { get => _sectionTitle; private set => SetProperty(ref _sectionTitle, value); }
    public string SectionDescription { get => _sectionDescription; private set => SetProperty(ref _sectionDescription, value); }
    public bool IsOverviewSection => ActiveSection is "Обзор" or "Обновления";
    public bool IsQueueSection => ActiveSection == "Очередь";
    public bool IsHistorySection => ActiveSection == "История";
    public bool IsSettingsSection => ActiveSection == "Настройки";
    public bool HasInstallJobs => InstallJobs.Count > 0;
    public bool IsInstallJobsEmpty => !HasInstallJobs;
    public bool HasHistory => HistoryItems.Count > 0;
    public bool IsFirstRun { get; private set; }
    public bool IsHistoryEmpty => !HasHistory;
    public int AvailableCount => Updates.Count;
    public int RequiresRestartCount => Updates.Count(update => update.RequiresRestart);
    public int SourceCount => Updates.Select(update => update.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    public string SourceSummary => SourceCount == 0 ? "Источники не проверены" : $"{SourceCount} {Pluralize(SourceCount, "источник", "источника", "источников")} онлайн";
    public int ActiveInstallProgress { get => _activeInstallProgress; private set => SetProperty(ref _activeInstallProgress, value); }
    public string ActiveInstallPhase { get => _activeInstallPhase; private set => SetProperty(ref _activeInstallPhase, value); }
    public string StatePath => _stateStore.StatePath;

    public string SelectedProfileId
    {
        get => _selectedProfileId;
        set { if (SetProperty(ref _selectedProfileId, value)) LoadProfileIntoEditor(); }
    }

    public string ProfileName { get => _profileName; set => SetProperty(ref _profileName, value); }
    public string ThemeChoice { get => _themeChoice; set => SetProperty(ref _themeChoice, value); }
    public string LocaleChoice { get => _localeChoice; set => SetProperty(ref _localeChoice, value); }
    public bool AutoScanEnabled { get => _autoScanEnabled; set => SetProperty(ref _autoScanEnabled, value); }
    public int AutoScanMinutes { get => _autoScanMinutes; set => SetProperty(ref _autoScanMinutes, Math.Clamp(value, 5, 1440)); }
    public bool NotificationsEnabled { get => _notificationsEnabled; set => SetProperty(ref _notificationsEnabled, value); }
    public bool GlobalHotkeyEnabled { get => _globalHotkeyEnabled; set => SetProperty(ref _globalHotkeyEnabled, value); }
    public string GlobalHotkeyText => "Ctrl+Alt+U";

    public async Task InitializeAsync()
    {
        _state = await _stateStore.LoadAsync();
        IsFirstRun = !_state.HasCompletedOnboarding;
        Profiles.Clear();
        foreach (var profile in _state.Profiles) Profiles.Add(profile);
        _selectedProfileId = _state.ActiveProfileId;
        LoadProfileIntoEditor();
        if (_state.CachedUpdates.Count > 0)
        {
            ReplaceUpdates(_state.CachedUpdates);
            IsDemoData = false;
            StatusText = "Показываем сохранённый результат";
            LastScanText = _state.LastScanAt is { } lastScan ? $"Последняя проверка {lastScan.ToLocalTime():dd.MM.yyyy HH:mm}" : "Сохранённый результат";
        }
        else LoadDemoData();
        RebuildHistory();
        await ScanAsync();
    }

    public void LoadDemoData()
    {
        ReplaceUpdates(DemoCatalog.Items);
        IsDemoData = true;
        StatusText = "Показываем пример данных до первой проверки";
        LastScanText = "Демо-режим до первой проверки";
    }

    public async Task ScanAsync()
    {
        if (IsBusy || IsInstalling) return;
        var startedAt = DateTimeOffset.Now;
        IsBusy = true;
        ErrorMessage = null;
        StatusText = "Проверяем источники обновлений...";
        try
        {
            var result = await _scanner.ScanAsync();
            LastScanText = $"Проверено {result.ScannedAt.ToLocalTime():dd.MM.yyyy HH:mm} за {Math.Max(1, (int)result.Duration.TotalSeconds)} с";
            _state.ScanHistory.Insert(0, new ScanHistoryEntry
            {
                StartedAt = startedAt,
                FinishedAt = DateTimeOffset.Now,
                Succeeded = result.Succeeded,
                UpdateCount = result.Updates.Count,
                DurationMs = (long)result.Duration.TotalMilliseconds,
                ErrorMessage = result.ErrorMessage
            });
            TrimHistory();
            if (result.Succeeded)
            {
                ReplaceUpdates(result.Updates);
                _state.CachedUpdates = result.Updates.ToList();
                _state.LastScanAt = result.ScannedAt;
                IsDemoData = false;
                StatusText = result.Updates.Count == 0 ? "Обновлений не найдено" : $"Найдено обновлений: {result.Updates.Count}";
                if (!IsFirstRun && NotificationsEnabled && result.Updates.Count > 0)
                    NotificationRequested?.Invoke(this, new AppNotification("Доступны обновления", $"Найдено обновлений: {result.Updates.Count}"));
            }
            else
            {
                StatusText = "Проверка не завершена";
                ErrorMessage = result.ErrorMessage ?? "Источник обновлений не ответил.";
            }
            await SaveStateAsync();
            RebuildHistory();
        }
        catch (OperationCanceledException) { StatusText = "Проверка отменена"; }
        catch (Exception exception) { StatusText = "Проверка не завершена"; ErrorMessage = exception.Message; }
        finally { IsBusy = false; }
    }

    public void RequestInstall()
    {
        if (SelectedUpdate is not null && !IsInstalling)
            InstallPreviewRequested?.Invoke(this, new InstallPreviewEventArgs(SelectedUpdate.ToCandidate()));
    }

    public async Task CompleteOnboardingAsync()
    {
        if (!IsFirstRun) return;
        _state.HasCompletedOnboarding = true;
        IsFirstRun = false;
        await SaveStateAsync();
    }

    public async Task ConfirmAndInstallAsync(UpdateCandidate update)
    {
        if (IsInstalling) return;
        var snapshotPath = await _stateStore.SaveInstallSnapshotAsync(update);
        var job = new InstallJobRecord { Update = update, Status = InstallJobStatus.Confirmed, SnapshotPath = snapshotPath, CreatedAt = DateTimeOffset.Now };
        _state.InstallHistory.Insert(0, job);
        var jobViewModel = new InstallJobRowViewModel(job);
        InstallJobs.Insert(0, jobViewModel);
        OnPropertyChanged(nameof(HasInstallJobs));
        OnPropertyChanged(nameof(IsInstallJobsEmpty));
        await SaveStateAsync();

        IsInstalling = true;
        _installCancellation = new CancellationTokenSource();
        job.Status = InstallJobStatus.Running;
        job.StartedAt = DateTimeOffset.Now;
        jobViewModel.Refresh();
        ActiveInstallPhase = "Запускаем WinGet";
        StatusText = $"Устанавливаем {update.Name}";
        try
        {
            var progress = new Progress<InstallProgress>(value =>
            {
                ActiveInstallProgress = value.Percent;
                ActiveInstallPhase = value.Phase;
                job.Progress = value.Percent;
                jobViewModel.Refresh();
            });
            var result = await _installer.InstallAsync(update, progress, _installCancellation.Token);
            job.Output = result.Output;
            job.ErrorMessage = result.ErrorMessage;
            job.Status = result.Succeeded ? result.RequiresRestart ? InstallJobStatus.RequiresRestart : InstallJobStatus.Succeeded : InstallJobStatus.Failed;
            StatusText = result.Succeeded ? result.RequiresRestart ? "Обновление установлено. Нужен перезапуск" : "Обновление установлено" : "Установка не завершена";
            if (NotificationsEnabled)
                NotificationRequested?.Invoke(this, result.Succeeded
                    ? new AppNotification("Обновление установлено", update.Name)
                    : new AppNotification("Установка не завершена", result.ErrorMessage ?? update.Name));
            if (!result.Succeeded) ErrorMessage = result.ErrorMessage ?? "WinGet не смог установить обновление.";
        }
        catch (OperationCanceledException) { job.Status = InstallJobStatus.Cancelled; job.ErrorMessage = "Установка отменена пользователем."; StatusText = "Установка отменена"; }
        catch (Exception exception) { job.Status = InstallJobStatus.Failed; job.ErrorMessage = exception.Message; ErrorMessage = exception.Message; StatusText = "Установка не завершена"; }
        finally
        {
            job.FinishedAt = DateTimeOffset.Now;
            jobViewModel.Refresh();
            _installCancellation.Dispose();
            _installCancellation = null;
            IsInstalling = false;
            ActiveInstallPhase = string.Empty;
            ActiveInstallProgress = 0;
            await SaveStateAsync();
            RebuildHistory();
        }
    }

    public void CancelInstall() => _installCancellation?.Cancel();

    public async Task ClearHistoryAsync()
    {
        _state.ScanHistory.Clear();
        _state.InstallHistory.Clear();
        InstallJobs.Clear();
        RebuildHistory();
        await SaveStateAsync();
        StatusText = "История очищена";
    }

    public async Task SaveSettingsAsync()
    {
        _profile.Name = string.IsNullOrWhiteSpace(ProfileName) ? "Основной профиль" : ProfileName.Trim();
        _profile.Theme = ThemeChoice is "Dark" ? "Dark" : "Light";
        _profile.Locale = LocaleChoice is "en-US" ? "en-US" : "ru-RU";
        _profile.AutoScanEnabled = AutoScanEnabled;
        _profile.AutoScanMinutes = Math.Clamp(AutoScanMinutes, 5, 1440);
        _profile.NotificationsEnabled = NotificationsEnabled;
        _profile.GlobalHotkeyEnabled = GlobalHotkeyEnabled;
        _state.ActiveProfileId = _profile.Id;
        await SaveStateAsync();
        ProfileChanged?.Invoke(this, EventArgs.Empty);
        StatusText = "Настройки сохранены локально";
    }

    public async Task ToggleThemeAsync()
    {
        ThemeChoice = ThemeChoice == "Dark" ? "Light" : "Dark";
        await SaveSettingsAsync();
    }

    public async Task MaybeAutoScanAsync()
    {
        if (AutoScanEnabled && !IsBusy && !IsInstalling) await ScanAsync();
    }

    public void StatusTextForSystem(string message) => StatusText = message;

    private async Task CreateProfileAsync()
    {
        var profile = new UserProfile { Id = Guid.NewGuid().ToString("N"), Name = $"Профиль {Profiles.Count + 1}", Theme = ThemeChoice, Locale = LocaleChoice };
        _state.Profiles.Add(profile);
        Profiles.Add(profile);
        SelectedProfileId = profile.Id;
        await SaveSettingsAsync();
        RaiseCommandStates();
    }

    private async Task DeleteProfileAsync()
    {
        if (Profiles.Count <= 1) return;
        var profile = Profiles.FirstOrDefault(item => item.Id == SelectedProfileId);
        if (profile is null) return;
        Profiles.Remove(profile);
        _state.Profiles.RemoveAll(item => item.Id == profile.Id);
        SelectedProfileId = Profiles[0].Id;
        await SaveSettingsAsync();
        RaiseCommandStates();
    }

    private void LoadProfileIntoEditor()
    {
        _profile = _state.Profiles.FirstOrDefault(profile => profile.Id == _selectedProfileId) ?? _state.Profiles.FirstOrDefault() ?? UserProfile.Default();
        _selectedProfileId = _profile.Id;
        ProfileName = _profile.Name;
        ThemeChoice = _profile.Theme;
        LocaleChoice = _profile.Locale;
        AutoScanEnabled = _profile.AutoScanEnabled;
        AutoScanMinutes = _profile.AutoScanMinutes;
        NotificationsEnabled = _profile.NotificationsEnabled;
        GlobalHotkeyEnabled = _profile.GlobalHotkeyEnabled;
        OnPropertyChanged(nameof(SelectedProfileId));
        ProfileChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ReplaceUpdates(IEnumerable<UpdateCandidate> updates)
    {
        Updates.Clear();
        foreach (var update in updates) Updates.Add(new UpdateRowViewModel(update));
        Sources.Clear();
        Sources.Add("Все источники");
        foreach (var source in Updates.Select(update => update.Source).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(source => source)) Sources.Add(source);
        SelectedSource = "Все источники";
        SelectedUpdate = Updates.FirstOrDefault();
        OnPropertyChanged(nameof(AvailableCount));
        OnPropertyChanged(nameof(RequiresRestartCount));
        OnPropertyChanged(nameof(SourceCount));
        OnPropertyChanged(nameof(SourceSummary));
        _updatesView.Refresh();
    }

    private bool FilterUpdate(object item)
    {
        if (item is not UpdateRowViewModel update) return false;
        var matchesSearch = string.IsNullOrWhiteSpace(SearchText) || update.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase) || update.Id.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
        var matchesSource = SelectedSource == "Все источники" || update.Source.Equals(SelectedSource, StringComparison.OrdinalIgnoreCase);
        var matchesSeverity = SelectedSeverity == "Любая важность" || update.SeverityLabel.Equals(SelectedSeverity, StringComparison.OrdinalIgnoreCase);
        return matchesSearch && matchesSource && matchesSeverity;
    }

    private void SelectSection(string? section)
    {
        if (string.IsNullOrWhiteSpace(section)) return;
        ActiveSection = section;
        (SectionTitle, SectionDescription) = section switch
        {
            "Обновления" => ("Все обновления", "Фильтры и полный список результатов WinGet."),
            "Очередь" => ("Очередь установки", "Подтверждённые операции, прогресс и отмена."),
            "История" => ("История операций", "Локальная история проверок и установок."),
            "Настройки" => ("Настройки приложения", "Профили, расписание, тема, язык и горячая клавиша."),
            _ => ("Центр обновлений Windows", "Сводка доступных обновлений и состояния источников.")
        };
        OnPropertyChanged(nameof(IsOverviewSection));
        OnPropertyChanged(nameof(IsQueueSection));
        OnPropertyChanged(nameof(IsHistorySection));
        OnPropertyChanged(nameof(IsSettingsSection));
        SectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private async Task SaveStateAsync() => await _stateStore.SaveAsync(_state);

    private void RebuildHistory()
    {
        HistoryItems.Clear();
        foreach (var scan in _state.ScanHistory.OrderByDescending(item => item.FinishedAt)) HistoryItems.Add(HistoryRowViewModel.FromScan(scan));
        foreach (var install in _state.InstallHistory.OrderByDescending(item => item.FinishedAt ?? item.CreatedAt)) HistoryItems.Add(HistoryRowViewModel.FromInstall(install));
        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(IsHistoryEmpty));
        if (ClearHistoryCommand is AsyncRelayCommand command) command.RaiseCanExecuteChanged();
    }

    private void TrimHistory()
    {
        if (_state.ScanHistory.Count > 100) _state.ScanHistory = _state.ScanHistory.OrderByDescending(item => item.FinishedAt).Take(100).ToList();
        if (_state.InstallHistory.Count > 100) _state.InstallHistory = _state.InstallHistory.OrderByDescending(item => item.FinishedAt ?? item.CreatedAt).Take(100).ToList();
    }

    private void RaiseCommandStates()
    {
        if (ScanCommand is AsyncRelayCommand scanCommand) scanCommand.RaiseCanExecuteChanged();
        if (InstallSelectedCommand is RelayCommand installCommand) installCommand.RaiseCanExecuteChanged();
        if (CancelInstallCommand is RelayCommand cancelCommand) cancelCommand.RaiseCanExecuteChanged();
        if (DeleteProfileCommand is AsyncRelayCommand deleteCommand) deleteCommand.RaiseCanExecuteChanged();
    }

    private static string Pluralize(int value, string one, string few, string many)
    {
        var mod10 = value % 10;
        var mod100 = value % 100;
        if (mod10 == 1 && mod100 != 11) return one;
        if (mod10 is >= 2 and <= 4 && (mod100 < 10 || mod100 >= 20)) return few;
        return many;
    }
}

public sealed class InstallPreviewEventArgs(UpdateCandidate update) : EventArgs
{
    public UpdateCandidate Update { get; } = update;
}

public sealed record AppNotification(string Title, string Message);

public sealed class UpdateRowViewModel(UpdateCandidate model)
{
    public string Name { get; } = model.Name;
    public string Id { get; } = model.Id;
    public string InstalledVersion { get; } = model.InstalledVersion;
    public string AvailableVersion { get; } = model.AvailableVersion;
    public string Source { get; } = model.Source;
    public UpdateSeverity Severity { get; } = model.Severity;
    public bool RequiresRestart { get; } = model.RequiresRestart;
    public string Notes { get; } = model.Notes ?? "Подробности появятся после синхронизации источника.";
    public string SeverityLabel => Severity switch
    {
        UpdateSeverity.Low => "Низкая",
        UpdateSeverity.High => "Высокая",
        UpdateSeverity.Critical => "Критическая",
        _ => "Средняя"
    };
    public Brush SeverityBrush => Severity switch
    {
        UpdateSeverity.Low => new SolidColorBrush(Color.FromRgb(63, 135, 101)),
        UpdateSeverity.High or UpdateSeverity.Critical => new SolidColorBrush(Color.FromRgb(190, 70, 70)),
        _ => new SolidColorBrush(Color.FromRgb(186, 120, 35))
    };
    public UpdateCandidate ToCandidate() => new(Name, Id, InstalledVersion, AvailableVersion, Source, Severity, RequiresRestart, Notes);
}

public sealed class InstallJobRowViewModel : ObservableObject
{
    private readonly InstallJobRecord _record;
    public InstallJobRowViewModel(InstallJobRecord record) => _record = record;
    public string Name => _record.Update.Name;
    public string Version => _record.Update.AvailableVersion;
    public string Source => _record.Update.Source;
    public int Progress => _record.Progress;
    public string ProgressText => Progress > 0 ? $"{Progress}%" : "Выполняется";
    public string StatusLabel => _record.Status switch
    {
        InstallJobStatus.Confirmed => "Подтверждено",
        InstallJobStatus.Running => "Установка",
        InstallJobStatus.Succeeded => "Готово",
        InstallJobStatus.RequiresRestart => "Нужен перезапуск",
        InstallJobStatus.Failed => "Ошибка",
        InstallJobStatus.Cancelled => "Отменено",
        _ => "Предпросмотр"
    };
    public string CreatedText => (_record.FinishedAt ?? _record.CreatedAt).ToLocalTime().ToString("dd.MM.yyyy HH:mm");
    public Brush StatusBrush => _record.Status switch
    {
        InstallJobStatus.Succeeded => new SolidColorBrush(Color.FromRgb(35, 132, 91)),
        InstallJobStatus.Failed => new SolidColorBrush(Color.FromRgb(196, 69, 69)),
        InstallJobStatus.RequiresRestart => new SolidColorBrush(Color.FromRgb(184, 121, 35)),
        _ => new SolidColorBrush(Color.FromRgb(49, 95, 209))
    };
    public void Refresh() => OnPropertyChanged(string.Empty);
}

public sealed class HistoryRowViewModel
{
    private HistoryRowViewModel(string kind, string title, string status, string timestamp, string details, Brush statusBrush)
    {
        Kind = kind; Title = title; Status = status; Timestamp = timestamp; Details = details; StatusBrush = statusBrush;
    }
    public string Kind { get; }
    public string Title { get; }
    public string Status { get; }
    public string Timestamp { get; }
    public string Details { get; }
    public Brush StatusBrush { get; }
    public static HistoryRowViewModel FromScan(ScanHistoryEntry entry) => new("Проверка", "Проверка WinGet", entry.Succeeded ? "Успешно" : "Ошибка", entry.FinishedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), entry.Succeeded ? $"Найдено обновлений: {entry.UpdateCount}. Время: {entry.DurationMs} мс" : entry.ErrorMessage ?? "Источник не ответил.", entry.Succeeded ? new SolidColorBrush(Color.FromRgb(35, 132, 91)) : new SolidColorBrush(Color.FromRgb(196, 69, 69)));
    public static HistoryRowViewModel FromInstall(InstallJobRecord entry) => new("Установка", entry.Update.Name, entry.Status switch { InstallJobStatus.Succeeded => "Установлено", InstallJobStatus.RequiresRestart => "Нужен перезапуск", InstallJobStatus.Cancelled => "Отменено", _ => "Ошибка" }, (entry.FinishedAt ?? entry.CreatedAt).ToLocalTime().ToString("dd.MM.yyyy HH:mm"), entry.ErrorMessage ?? $"{entry.Update.InstalledVersion} → {entry.Update.AvailableVersion}", entry.Status is InstallJobStatus.Succeeded or InstallJobStatus.RequiresRestart ? new SolidColorBrush(Color.FromRgb(35, 132, 91)) : new SolidColorBrush(Color.FromRgb(196, 69, 69)));
}

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; OnPropertyChanged(propertyName); return true;
    }
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

public sealed class RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null) : ICommand
{
    private readonly Action<object?> _execute = execute;
    private readonly Func<object?, bool> _canExecute = canExecute ?? (_ => true);
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _canExecute(parameter);
    public void Execute(object? parameter) => _execute(parameter);
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

public sealed class AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    private readonly Func<Task> _execute = execute;
    private readonly Func<bool> _canExecute = canExecute ?? (() => true);
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => _canExecute();
    public async void Execute(object? parameter) => await _execute();
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
