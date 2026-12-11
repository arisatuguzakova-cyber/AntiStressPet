# Антистресс-питомец

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![WPF](https://img.shields.io/badge/WPF-0078D4?logo=windows)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Виртуальный кот на рабочем столе Windows. Без рамки и фона, поверх окон: сидит, бегает, спит, его можно таскать и ронять.

<p align="center">
  <img src="Assets/sit_sheet.png" alt="Кот сидит" width="220" />
  <img src="Assets/sleep_sheet.png" alt="Кот спит" width="220" />
</p>

## Для преподавателя — с чего начать

1. Запустить: [Releases](https://github.com/arisatuguzakova-cyber/AntiStressPet/releases/latest) → `AntiStressPet-win-x64.zip` → распаковать → `AntiStressPet.exe` (.NET ставить не нужно).
2. Карта проекта: [Docs/Для_преподавателя.md](Docs/Для_преподавателя.md)
3. ТЗ и приёмка: [ТЗ](Docs/ТЗ_AntiStressPet.docx) · [проверка](Docs/Проверка_приёмки.md)
4. Код — таблица ниже.

| Что смотреть | Файл |
| --- | --- |
| Прозрачное окно | [`MainWindow.xaml`](MainWindow.xaml) |
| MVVM, сон через 5 мин | [`ViewModels/PetViewModel.cs`](ViewModels/PetViewModel.cs) |
| Анимации, мышь, падение | [`MainWindow.xaml.cs`](MainWindow.xaml.cs) |
| Настройки и ошибки | [`Models/AppSettings.cs`](Models/AppSettings.cs) |
| Звук | [`Services/SoundService.cs`](Services/SoundService.cs) |
| Трей | [`Services/TrayService.cs`](Services/TrayService.cs) |
| Громкость | [`SettingsWindow.xaml`](SettingsWindow.xaml) |

## Скачать

**[AntiStressPet 1.0.0 для Windows](https://github.com/arisatuguzakova-cyber/AntiStressPet/releases/latest)**

1. Скачать `AntiStressPet-win-x64.zip`
2. Распаковать (`AntiStressPet.exe` и папка `Assets` рядом)
3. Запустить exe

.NET устанавливать не нужно. Windows 10/11, 64-bit.

## Возможности

- Прозрачное окно поверх всех программ
- Сидит, бегает, спит (через 5 минут без действий)
- Клик, перетаскивание, падение со звуком
- Иконка в трее и окно настроек
- Настройки сохраняются в `%LocalAppData%\AntiStressPet\settings.json`

## Управление

| Действие | Результат |
| --- | --- |
| Клик ЛКМ | Звук и короткая реакция |
| Тащить ЛКМ | Летит за курсором |
| Отпустить | Падает вниз |
| ПКМ или иконка у часов | Меню |

## Сборка из исходников

Нужен [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/arisatuguzakova-cyber/AntiStressPet.git
cd AntiStressPet
dotnet run -c Release
```

Готовый exe без установки .NET:

```powershell
dotnet publish -c Release -o .\publish
```

## Структура

```
Assets/          спрайты и звуки
Docs/            ТЗ и руководства
Models/          сохранение настроек
ViewModels/      логика состояний (MVVM)
Services/        звук и трей
MainWindow.*     окно питомца
SettingsWindow.* громкость
```

## Документы

- [Руководство пользователя](Docs/Руководство_пользователя.md)
- [Инструкция по сборке](Docs/Инструкция_по_сборке.md)
- [ТЗ](Docs/ТЗ_AntiStressPet.docx)

## Лицензия

MIT — [LICENSE](LICENSE).
