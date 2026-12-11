# Антистресс-питомец

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4?logo=windows)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Windows](https://img.shields.io/badge/OS-Windows%2010%2F11-blue)](https://www.microsoft.com/windows)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Виртуальный кот на рабочем столе Windows: прозрачное окно без рамки, поверх всех программ. Сидит, бегает, спит, его можно таскать и ронять. Звуки, трей и настройки сохраняются после выключения компьютера.

## Скачать (без установки .NET)

**[Скачать AntiStressPet 1.0.0 для Windows](https://github.com/arisatuguzakova-cyber/AntiStressPet/releases/latest)**

1. На странице Releases скачайте `AntiStressPet-win-x64.zip`
2. Распакуйте архив (файл `.exe` и папка `Assets` должны лежать рядом)
3. Запустите `AntiStressPet.exe`

.NET ставить не нужно. Нужен только Windows 10/11, 64-bit.

<p align="center">
  <img src="Assets/sit_sheet.png" alt="Спрайт питомца: два кадра сидения" width="256" />
</p>

<p align="center"><i>Пиксельный кот из <code>Assets/</code> — без фона, поверх окон.</i></p>

## Возможности

- Прозрачное окно (`WindowStyle=None`, `AllowsTransparency=True`), всегда поверх других окон
- Состояния: сидит, бегает, спит, таскается, падает, реакция на клик
- Автоповедение: сидит ↔ бегает; после 5 минут без действий — спит
- Звуки: клик (два звука по очереди), бег, сон, падение
- Иконка в трее: показать / спрятать, звук, настройки, выход
- Окно настроек: звук и громкость
- Настройки в `%LocalAppData%\AntiStressPet\settings.json`
- **MVVM**: логика в `PetViewModel`, отрисовка в `MainWindow`
- Если файл настроек повреждён — `MessageBox` и запись в `errors.log`

## Управление

| Действие | Результат |
| --- | --- |
| Клик ЛКМ | Звук «тыка» или альтернативный — по очереди; короткая анимация |
| Клик по спящему | Просыпается |
| Зажать ЛКМ и тащить | Кот летит за курсором |
| Отпустить ЛКМ | Падает вниз, звук приземления |
| ПКМ по коту | Меню: спрятать, звук, уложить спать, настройки, выход |
| Иконка у часов | То же меню |
| Ничего не делать 5 мин | Засыпает |

## Требования

- Windows 10 или 11 (64-bit)
- Готовый zip из Releases — **без установки .NET**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) нужен только если собираете код сами

## Запуск готовой программы

```powershell
dotnet publish -c Release -o .\publish
```

Двойной клик по `publish\AntiStressPet.exe`. Окно «You must install .NET Desktop Runtime» появляться не должно.

Из исходников (для разработки):

```powershell
git clone https://github.com/arisatuguzakova-cyber/AntiStressPet.git
cd AntiStressPet
dotnet run -c Release
```

## Где лежат данные

| Что | Где |
| --- | --- |
| Звук, громкость, позиция, видимость | `%LocalAppData%\AntiStressPet\settings.json` |
| Журнал ошибок | `%LocalAppData%\AntiStressPet\errors.log` |
| Текущее состояние (сидит / бегает / спит) | Только в памяти — после запуска снова «сидит» |
| Спрайты и звуки | `Assets/` в репозитории |

`Win + R` → `%LocalAppData%\AntiStressPet`

## Архитектура

```
View            MainWindow, SettingsWindow     спрайты, анимации, мышь, UI
ViewModel       ViewModels/PetViewModel        состояния, простой, Save()
Model           Models/AppSettings             JSON на диск
Services        SoundService, TrayService      звук (NAudio), иконка трея
```

Пути к файлу настроек и значения по умолчанию — `private const` / `public const`.

## Структура репозитория

```
AntiStressPet/
├── Assets/                 спрайты PNG, звуки WAV, иконка
├── Docs/                   ТЗ, руководства, блок-схемы
├── Models/AppSettings.cs
├── ViewModels/PetViewModel.cs
├── Services/               звук и трей
├── MainWindow.xaml[.cs]
├── SettingsWindow.xaml[.cs]
├── PetState.cs
├── LICENSE
└── README.md
```

## Документы

- [Техническое задание](Docs/ТЗ_AntiStressPet.docx)
- [Руководство пользователя](Docs/Руководство_пользователя.md)
- [Инструкция по сборке](Docs/Инструкция_по_сборке.md)
- [Части проекта](Docs/Части_проекта.txt)

## Лицензия

MIT — см. [LICENSE](LICENSE).
