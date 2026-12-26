using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using Tesselware.UpdateRadar.Core.Demo;
using Tesselware.UpdateRadar.Core.Models;
using Tesselware.UpdateRadar.Core.Services;

namespace Tesselware.UpdateRadar.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private readonly IUpdateScanner _scanner;
    private readonly ICollectionView _updatesView;
    private string _searchText = string.Empty;
    private string _selectedSource = "Все источники";
    private string _selectedSeverity = "Любая важность";
    private UpdateRowViewModel? _selectedUpdate;
    private bool _isBusy;
    private bool _isDemoData = true;
    private string _statusText = "Готово к проверке";
    private string _lastScanText = "Ещё не проверяли";
    private string? _errorMessage;
    private string _activeSection = "Обзор";
    private string _sectionTitle = "Центр обновлений Windows";
    private string _sectionDescription = "Сводка доступных обновлений и состояния источников.";

    public MainViewModel(IUpdateScanner scanner)
    {
        _scanner = scanner;
        Updates = new ObservableCollection<UpdateRowViewModel>();
        Sources = new ObservableCollection<string> { "Все источники" };
        Severities = new ObservableCollection<string> { "Любая важность", "Низкая", "Средняя", "Высокая", "Критическая" };
        _updatesView = CollectionViewSource.GetDefaultView(Updates);
        _updatesView.Filter = FilterUpdate;
        ScanCommand = new AsyncRelayCommand(ScanAsync, () => !IsBusy);
        ClearSearchCommand = new RelayCommand(_ => SearchText = string.Empty);
        SelectSectionCommand = new RelayCommand(parameter => SelectSection(parameter as string));
    }

    public ObservableCollection<UpdateRowViewModel> Updates { get; }
    public ObservableCollection<string> Sources { get; }
    public ObservableCollection<string> Severities { get; }
    public ICollectionView UpdatesView => _updatesView;
    public ICommand ScanCommand { get; }
    public ICommand ClearSearchCommand { get; }
    public ICommand SelectSectionCommand { get; }
    public event EventHandler? SectionChanged;

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                _updatesView.Refresh();
            }
        }
    }

    public string SelectedSource
    {
        get => _selectedSource;
        set
        {
            if (SetProperty(ref _selectedSource, value))
            {
                _updatesView.Refresh();
            }
        }
    }

    public string SelectedSeverity
    {
        get => _selectedSeverity;
        set
        {
            if (SetProperty(ref _selectedSeverity, value))
            {
                _updatesView.Refresh();
            }
        }
    }

    public UpdateRowViewModel? SelectedUpdate
    {
        get => _selectedUpdate;
        set => SetProperty(ref _selectedUpdate, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                OnPropertyChanged(nameof(IsNotBusy));
                if (ScanCommand is AsyncRelayCommand command)
                {
                    command.RaiseCanExecuteChanged();
                }
            }
        }
    }

    public bool IsNotBusy => !IsBusy;

    public bool IsDemoData
    {
        get => _isDemoData;
        private set => SetProperty(ref _isDemoData, value);
    }

    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public string LastScanText
    {
        get => _lastScanText;
        private set => SetProperty(ref _lastScanText, value);
    }

    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetProperty(ref _errorMessage, value))
            {
                OnPropertyChanged(nameof(HasError));
            }
        }
    }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    public string ActiveSection
    {
        get => _activeSection;
        private set => SetProperty(ref _activeSection, value);
    }

    public string SectionTitle
    {
        get => _sectionTitle;
        private set => SetProperty(ref _sectionTitle, value);
    }

    public string SectionDescription
    {
        get => _sectionDescription;
        private set => SetProperty(ref _sectionDescription, value);
    }

    public bool IsSectionPreview => !ActiveSection.Equals("Обзор", StringComparison.Ordinal);

    public int AvailableCount => Updates.Count;
    public int RequiresRestartCount => Updates.Count(update => update.RequiresRestart);
    public int SourceCount => Updates.Select(update => update.Source).Distinct(StringComparer.OrdinalIgnoreCase).Count();
    public string SourceSummary => SourceCount == 0 ? "Источники не проверены" : $"{SourceCount} {Pluralize(SourceCount, "источник", "источника", "источников")} онлайн";

    public void LoadDemoData()
    {
        ReplaceUpdates(DemoCatalog.Items);
        IsDemoData = true;
        StatusText = "Показываем пример данных";
        LastScanText = "Демо-режим до первой проверки";
    }

    public async Task InitializeAsync()
    {
        LoadDemoData();
        await ScanAsync();
    }

    public async Task ScanAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        StatusText = "Проверяем источники обновлений...";
        try
        {
            var result = await _scanner.ScanAsync();
            LastScanText = $"Проверено {result.ScannedAt.ToLocalTime():dd.MM.yyyy HH:mm} за {Math.Max(1, (int)result.Duration.TotalSeconds)} с";
            if (result.Succeeded)
            {
                ReplaceUpdates(result.Updates);
                IsDemoData = false;
                StatusText = result.Updates.Count == 0 ? "Обновлений не найдено" : $"Найдено обновлений: {result.Updates.Count}";
            }
            else
            {
                StatusText = "Проверка не завершена";
                ErrorMessage = result.ErrorMessage ?? "Источник обновлений не ответил.";
            }
        }
        catch (OperationCanceledException)
        {
            StatusText = "Проверка отменена";
        }
        catch (Exception exception)
        {
            StatusText = "Проверка не завершена";
            ErrorMessage = exception.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ReplaceUpdates(IEnumerable<UpdateCandidate> updates)
    {
        Updates.Clear();
        foreach (var update in updates)
        {
            Updates.Add(new UpdateRowViewModel(update));
        }

        Sources.Clear();
        Sources.Add("Все источники");
        foreach (var source in Updates.Select(update => update.Source).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(source => source))
        {
            Sources.Add(source);
        }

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
        if (item is not UpdateRowViewModel update)
        {
            return false;
        }

        var matchesSearch = string.IsNullOrWhiteSpace(SearchText)
            || update.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || update.Id.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
        var matchesSource = SelectedSource == "Все источники" || update.Source.Equals(SelectedSource, StringComparison.OrdinalIgnoreCase);
        var matchesSeverity = SelectedSeverity == "Любая важность" || update.SeverityLabel.Equals(SelectedSeverity, StringComparison.OrdinalIgnoreCase);
        return matchesSearch && matchesSource && matchesSeverity;
    }

    private void SelectSection(string? section)
    {
        if (string.IsNullOrWhiteSpace(section))
        {
            return;
        }

        ActiveSection = section;
        (SectionTitle, SectionDescription) = section switch
        {
            "Обновления" => ("Все обновления", "Фильтры и полный список результатов WinGet."),
            "Очередь" => ("Очередь установки", "Здесь появится очередь после включения подписанного install provider."),
            "История" => ("История проверок", "Здесь появится локальная история сканирований и результатов."),
            "Настройки" => ("Настройки приложения", "Тема, язык и безопасное поведение Update Radar."),
            _ => ("Центр обновлений Windows", "Сводка доступных обновлений и состояния источников.")
        };
        OnPropertyChanged(nameof(IsSectionPreview));
        SectionChanged?.Invoke(this, EventArgs.Empty);
        if (!section.Equals("Обзор", StringComparison.Ordinal))
        {
            StatusText = $"Раздел «{section}» подготовлен для следующего этапа MVP";
        }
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
}

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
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
