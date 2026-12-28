<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# Tesselware Update Radar
[Product page](https://tesselware.github.io/site/apps/update-radar/) · [Latest release](https://github.com/Tesselware/update-radar/releases/latest) · [Actions](https://github.com/Tesselware/update-radar/actions)


Нативный Windows 11 клиент для поиска и подтверждённой установки обновлений приложений через WinGet. Версия 0.3.0.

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

Проверка запускает read-only команду `winget upgrade --include-unknown --disable-interactivity`. Установка выполняется отдельной командой только после preview и явного подтверждения. Перед запуском сохраняется локальный snapshot сведений об обновлении. WinGet не предоставляет общий rollback, поэтому отмена доступна во время текущего процесса.

## Функции 0.3.0

- локальная persistence в `%LOCALAPPDATA%\Tesselware Labs\Update Radar\state.json`;
- профили с настройками темы, языка, расписания и горячей клавиши;
- история проверок и установок;
- очередь установки с прогрессом, ошибками и отменой;
- глобальная горячая клавиша `Ctrl+Alt+U`, включается в настройках;
- клавиатурные сочетания `Ctrl+R`, `Ctrl+K` и `Ctrl+L`;
- preview установки с издателем источника, версиями и подтверждением;
- обработка повреждённого state-файла с сохранением corrupt backup.

## Portable package

```powershell
pwsh -File scripts/package.ps1
```

Архив появится в `release/Tesselware.UpdateRadar-0.3.0-win-x64.zip`.

## Installer

```powershell
pwsh -File scripts/build-installer.ps1
```

При наличии Inno Setup создаётся классический installer. Без `ISCC.exe` скрипт собирает self-contained fallback `release/installer/Tesselware.UpdateRadar.Setup.exe`.

## Документация

- [Архитектура](docs/architecture.md)
- [UX/UI](docs/ux-ui.md)
- [Threat model](docs/threat-model.md)
- [Roadmap](roadmap.md)
- [Release notes 0.3.0](release-notes.md)
- [Privacy note](PRIVACY.md)
- [License](LICENSE)



