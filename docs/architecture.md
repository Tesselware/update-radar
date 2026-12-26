# Архитектура MVP

## Цель

Tesselware Update Radar. Нативный Windows 11 клиент Tesselware Labs для просмотра доступных обновлений приложений. MVP выполняет безопасное read-only действие. Он запускает `winget upgrade --include-unknown --disable-interactivity`, читает табличный вывод и показывает его в UI. Установка пакетов в MVP отключена.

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

## API и границы

Core содержит только контракт `IUpdateScanner`, модели, парсер и реализацию WinGet. WPF слой не работает с процессами и файловой системой напрямую. Это позволяет подменить WinGet тестовым scanner и добавить будущие источники отдельными адаптерами.

Публичный MVP API источника:

```csharp
Task<ScanResult> ScanAsync(CancellationToken cancellationToken = default);
```

Следующий этап может добавить `InstallProvider`, но его нельзя смешивать со scanner. Установка требует отдельной модели разрешений, подписей, журнала и подтверждения пользователя.

## Хранение данных

MVP не сохраняет установщики и не меняет системные файлы. Состояние экрана живёт в памяти процесса. Для следующей версии планируется SQLite с таблицами `apps`, `updates`, `sources`, `scan_runs` и `settings`. Миграции должны быть версионированы. Секреты источников, если они появятся, следует хранить в Windows Credential Manager.

## Ограничения

- Формат вывода WinGet зависит от версии клиента и локали. Парсер покрывает табличный вывод с русским заголовком и использует устойчивое разделение по колонкам.
- В MVP нет установки, rollback, автоматического расписания и фонового агента.
- Точный размер пакета, release notes и требование перезапуска не приходят из базовой таблицы WinGet, поэтому UI оставляет их для следующего API-слоя.
- Для сборки нужен Windows SDK и .NET 8 SDK. Запуск приложения требует Windows 10 или Windows 11 с доступным `winget.exe`.

## Проверки

- `dotnet build Tesselware.UpdateRadar.sln --configuration Release`
- `dotnet test Tesselware.UpdateRadar.sln --configuration Release`
- ручная проверка `winget upgrade --include-unknown --disable-interactivity`
