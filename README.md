# Tesselware Update Radar
[Product page](https://tesselware.github.io/site/apps/update-radar/) · [Latest release](https://github.com/Tesselware/update-radar/releases/latest) · [Actions](https://github.com/Tesselware/update-radar/actions)


Нативный Windows 11 MVP для просмотра доступных обновлений приложений через WinGet. Версия 0.1.0.

## Запуск

Требования. Windows 10/11, .NET 8 SDK и доступный `winget.exe`.

```powershell
dotnet restore Tesselware.UpdateRadar.sln
dotnet run --project src/Tesselware.UpdateRadar/Tesselware.UpdateRadar.csproj
```

## Проверка

```powershell
dotnet build Tesselware.UpdateRadar.sln --configuration Release
dotnet test Tesselware.UpdateRadar.sln --configuration Release
```

MVP запускает только read-only команду `winget upgrade --include-unknown --disable-interactivity`. Установка пакетов и запрос UAC отключены.

## Portable package

```powershell
pwsh -File scripts/package.ps1
```

Архив появится в `release/Tesselware.UpdateRadar-0.1.0-win-x64.zip`.

## Installer

```powershell
pwsh -File scripts/build-installer.ps1
```

Для `.exe` установщика нужен Inno Setup. Если `ISCC.exe` не найден, portable ZIP всё равно создаётся, а исходник остаётся в `installer/Tesselware.UpdateRadar.iss`.

## Документация

- [Архитектура](docs/architecture.md)
- [UX/UI](docs/ux-ui.md)
- [Threat model](docs/threat-model.md)
- [Roadmap](roadmap.md)
- [Privacy note](PRIVACY.md)
- [License](LICENSE)

