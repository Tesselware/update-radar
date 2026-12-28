# Архитектура 0.3.0

## Цель

Tesselware Update Radar. Нативный Windows 11 клиент Tesselware Labs для поиска и подтверждённой установки обновлений приложений. Проверка запускает read-only команду `winget upgrade --include-unknown --disable-interactivity`. Write-flow выполняется отдельной командой после preview и явного подтверждения.

## Выбор платформы

Использован C#/.NET 8 WPF. WinUI 3 требует Windows App SDK и отдельной среды сборки. В текущем окружении доступен Windows Desktop SDK без установленного Windows App SDK workload. WPF даёт нативный Windows UI, работает офлайн после restore и позволяет выдержать Fluent-подход через собственные стили, токены цвета и системный шрифт Segoe UI Variable.

## Структура

```text
src/
  Tesselware.UpdateRadar.Core/
    Models.cs                 модели обновлений и результата сканирования
    IUpdateScanner.cs         контракт источника
    WingetOutputParser.cs     разбор вывода WinGet
    WingetUpdateScanner.cs    read-only запуск WinGet
    WingetUpdateInstaller.cs  подтверждённый write-flow WinGet
    StateStore.cs             JSON persistence и snapshots
    DemoCatalog.cs            локальные данные для первого кадра и offline fallback UI
  Tesselware.UpdateRadar/
    App.xaml                  ресурсы темы и локализации
    MainWindow.xaml           главный экран
    MainWindow.xaml.cs        минимальные UI-события
    ViewModels/MainViewModel.cs
    Resources/                светлая, тёмная и языковые словари
tests/
  Tesselware.UpdateRadar.Tests/
    WingetOutputParserTests.cs
```

## Поток данных

1. Главное окно сначала показывает локальный demo catalog, чтобы первый кадр был информативным.
2. `WingetUpdateScanner` запускает отдельный процесс без shell execute, без UAC и без команды установки.
3. stdout и stderr читаются асинхронно с UTF-8.
4. `WingetOutputParser` извлекает имя, идентификатор, текущую и доступную версию, источник.
5. ViewModel обновляет коллекцию, фильтры, счётчики и карточку деталей.
6. Ошибка источника сохраняет последний видимый набор данных и показывает сообщение в UI.

## Persistence и профили

`JsonStateStore` хранит состояние в `%LOCALAPPDATA%\Tesselware Labs\Update Radar\state.json`. Сохраняются активный профиль, параметры автопроверки, кэш обновлений, история scan и история install jobs. Запись идёт через временный файл, затем выполняется замена целевого файла. Повреждённый JSON перемещается в файл `state.json.corrupt-*`.

Перед установкой создаётся snapshot в `snapshots/`. Snapshot содержит UpdateCandidate и дату создания. Он используется для аудита и истории. WinGet не предоставляет общего rollback API, поэтому snapshot не объявляется механизмом восстановления бинарных файлов.

## Write-flow

`WingetUpdateInstaller` запускает `winget upgrade --id <id> --exact --include-unknown --accept-source-agreements --accept-package-agreements --disable-interactivity`. ID передаётся через `ProcessStartInfo.ArgumentList`. UI показывает preview и получает явное подтверждение через отдельное окно. После подтверждения ViewModel создаёт job, сохраняет snapshot, показывает прогресс и записывает stdout, stderr и exit code.

Отмена вызывает `CancellationToken`, затем выполняется best-effort `Process.Kill(entireProcessTree: true)`. Система не обещает rollback после того, как установщик уже изменил файлы.

## Windows API

- `Process` и WinGet для scan и install.
- `RegisterHotKey`, `UnregisterHotKey` и `HwndSource.AddHook` для опционального `Ctrl+Alt+U`.
- `%LOCALAPPDATA%` через `Environment.SpecialFolder.LocalApplicationData`.
- WPF input bindings для локальных keyboard shortcuts.

## API и границы

Core содержит только контракт `IUpdateScanner`, модели, парсер и реализацию WinGet. WPF слой не работает с процессами и файловой системой напрямую. Это позволяет подменить WinGet тестовым scanner и добавить будущие источники отдельными адаптерами.

Публичный MVP API источника:

```csharp
Task<ScanResult> ScanAsync(CancellationToken cancellationToken = default);
```

Следующий этап может добавить `InstallProvider`, но его нельзя смешивать со scanner. Установка требует отдельной модели разрешений, подписей, журнала и подтверждения пользователя.

## Хранение данных

Приложение не сохраняет установщики и не хранит секреты. Профили, кэш, историю и snapshots оно сохраняет локально в JSON. Для следующей версии планируется SQLite с таблицами `apps`, `updates`, `sources`, `scan_runs`, `install_jobs` и `settings`. Миграции должны быть версионированы. Секреты источников, если они появятся, следует хранить в Windows Credential Manager.

## Ограничения

- Формат вывода WinGet зависит от версии клиента и локали. Парсер покрывает табличный вывод с русским заголовком и использует устойчивое разделение по колонкам.
- WinGet не предоставляет общий rollback. Snapshot хранит сведения перед установкой и используется для аудита.
- Автопроверка работает, пока приложение открыто. Фоновый агент остаётся следующим этапом.
- Точный размер пакета, release notes и требование перезапуска не приходят из базовой таблицы WinGet, поэтому UI оставляет их для следующего API-слоя.
- Для сборки нужен Windows SDK и .NET 8 SDK. Запуск приложения требует Windows 10 или Windows 11 с доступным `winget.exe`.

## Проверки

- `dotnet build Tesselware.UpdateRadar.sln --configuration Release`
- `dotnet test Tesselware.UpdateRadar.sln --configuration Release`
- ручная проверка `winget upgrade --include-unknown --disable-interactivity`

