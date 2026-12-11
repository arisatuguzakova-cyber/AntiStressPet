# Антистресс-питомец

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4?logo=windows)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Windows](https://img.shields.io/badge/OS-Windows%2010%2F11-blue)](https://www.microsoft.com/windows)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Виртуальный кот на рабочем столе Windows. Прозрачное окно без рамки, поверх программ: сидит, бегает, спит, его можно таскать и ронять. Настройки не сбрасываются после выключения ПК.

<p align="center">
  <img src="Assets/sit_sheet.png" alt="Спрайт питомца" width="256" />
  &nbsp;
  <img src="Assets/sleep_sheet.png" alt="Спрайт сна" width="256" />
</p>

---

## Для преподавателя — с чего начать

1. **Запустить программу** (без установки .NET):  
   [Releases → AntiStressPet 1.0.0](https://github.com/arisatuguzakova-cyber/AntiStressPet/releases/latest)  
   скачать `AntiStressPet-win-x64.zip` → распаковать → `AntiStressPet.exe`
2. **Прочитать карту проекта:** [Docs/Для_преподавателя.md](Docs/Для_преподавателя.md)
3. **Сверить с ТЗ:** [Docs/ТЗ_AntiStressPet.docx](Docs/ТЗ_AntiStressPet.docx) и [Docs/Проверка_приёмки.md](Docs/Проверка_приёмки.md)
4. **Посмотреть код по ролям:** таблица ниже
5. **История работы:** вкладка [Commits](https://github.com/arisatuguzakova-cyber/AntiStressPet/commits/master) — части от каркаса к полной логике

| Что проверить | Файл |
| --- | --- |
| Прозрачное окно | [`MainWindow.xaml`](MainWindow.xaml) |
| MVVM, сон через 5 мин | [`ViewModels/PetViewModel.cs`](ViewModels/PetViewModel.cs) |
| Анимации WPF, мышь, падение | [`MainWindow.xaml.cs`](MainWindow.xaml.cs) |
| Константы, Save/Load, журнал ошибок | [`Models/AppSettings.cs`](Models/AppSettings.cs) |
| Звук | [`Services/SoundService.cs`](Services/SoundService.cs) |
| Трей | [`Services/TrayService.cs`](Services/TrayService.cs) |
| Настройки громкости | [`SettingsWindow.xaml`](SettingsWindow.xaml) |

Полный список документов: [Docs/README.md](Docs/README.md).

---

## Возможности

- Прозрачное окно (`WindowStyle=None`, `AllowsTransparency=True`), поверх всех окон
- Состояния: сидит, бегает, спит, таскается, падает, реакция на клик
- Сидит ↔ бегает по таймеру; сон после 5 минут без действий
- Звуки клика (два по очереди), бега, сна, падения
- Трей: показать / спрятать, звук, настройки, выход
- Настройки: `%LocalAppData%\AntiStressPet\settings.json`
- MVVM: логика в `PetViewModel`, отрисовка в `MainWindow`
- Повреждённый JSON: `MessageBox` и `errors.log`

## Управление

| Действие | Результат |
| --- | --- |
| Клик ЛКМ | Звук клика (по очереди два файла) и анимация |
| Клик по спящему | Просыпается |
| Зажать ЛКМ и тащить | Летит за курсором |
| Отпустить ЛКМ | Падает, звук приземления |
| ПКМ / иконка у часов | Меню |
| 5 минут без действий | Спит |

## Скачать

**[Скачать AntiStressPet 1.0.0 для Windows](https://github.com/arisatuguzakova-cyber/AntiStressPet/releases/latest)**

Пользователю .NET не нужен.

1. Скачать `AntiStressPet-win-x64.zip`
2. Распаковать так, чтобы `AntiStressPet.exe` и папка `Assets` были рядом
3. Запустить exe

Сборка из исходников (нужен [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)):

```powershell
git clone https://github.com/arisatuguzakova-cyber/AntiStressPet.git
cd AntiStressPet
dotnet run -c Release
```

Автономный exe:

```powershell
dotnet publish -c Release -o .\publish
```

Подробности: [Docs/Инструкция_по_сборке.md](Docs/Инструкция_по_сборке.md).

## Архитектура

```
View        MainWindow, SettingsWindow     спрайты, Storyboard, мышь
ViewModel   PetViewModel                   состояния, простой, Persist()
Model       AppSettings                    JSON на диск
Services    SoundService, TrayService      NAudio, NotifyIcon
```

Пути и значения по умолчанию — константы в `AppSettings`.  
Состояние «сидит / бегает / спит» в файл **не** пишется (только в памяти).

Блок-схемы: [поведение](Docs/Блок_схема_приложения.drawio) · [хранение настроек](Docs/Хранение_настроек.drawio) (открыть в [draw.io](https://app.diagrams.net/)).

## Структура репозитория

```
AntiStressPet/
├── Assets/                      спрайты PNG, звуки WAV, иконка
├── Docs/                        ТЗ, руководства, схемы, приёмка
├── Models/AppSettings.cs
├── ViewModels/PetViewModel.cs
├── Services/                    звук и трей
├── MainWindow.xaml[.cs]
├── SettingsWindow.xaml[.cs]
├── PetState.cs
├── LICENSE
└── README.md
```

## Лицензия

MIT — [LICENSE](LICENSE).
