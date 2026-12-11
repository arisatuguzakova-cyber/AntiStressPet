# Антистресс-питомец

[![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/8.0)
[![WPF](https://img.shields.io/badge/UI-WPF-0078D4?logo=windows)](https://learn.microsoft.com/dotnet/desktop/wpf/)
[![Windows](https://img.shields.io/badge/OS-Windows%2010%2F11-blue)](https://www.microsoft.com/windows)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

Виртуальный кот на рабочем столе Windows: прозрачное окно без рамки, поверх всех программ. Сидит, бегает, засыпает, реагирует на клик. Настройки остаются после выключения компьютера.

<p align="center">
  <img src="Assets/sit_sheet.png" alt="Спрайт питомца: два кадра сидения" width="256" />
</p>

<p align="center"><i>Пиксельный кот из <code>Assets/</code> — без фона, поверх окон.</i></p>

## Возможности

- Прозрачное окно (`WindowStyle=None`, `AllowsTransparency=True`), всегда поверх других окон
- Спрайты состояний: сидит, бегает, спит, прыжок, реакция на клик
- Автоповедение: сидит ↔ бегает; после 5 минут без действий — спит
- Клик ЛКМ будит или запускает короткую реакцию
- Настройки пишутся в `%LocalAppData%\AntiStressPet\settings.json`
- Архитектура **MVVM**: логика в `PetViewModel`, отрисовка в `MainWindow`
- Если `settings.json` повреждён — предупреждение и запись в `errors.log`

## Управление

| Действие | Результат |
| --- | --- |
| Клик ЛКМ | Реакция спрайтом `click` (спящий просыпается) |
| ПКМ | Меню → Выход (позиция сохраняется) |
| Ничего не делать 5 мин | Питомец засыпает |
| Закрыть приложение | Позиция и настройки пишутся на диск |

## Требования

- Windows 10 или 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (чтобы собрать из исходников)
- Либо [.NET 8 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/8.0), если запускаете не self-contained сборку

## Запуск из исходников

```powershell
git clone https://github.com/arisatuguzakova-cyber/AntiStressPet.git
cd AntiStressPet
dotnet run -c Release
```

Автономная сборка (двойной клик, .NET отдельно ставить не нужно):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -o .\publish
```

Затем откройте `publish\AntiStressPet.exe`. Если обычный exe просит «Install .NET Desktop Runtime» — используйте именно эту команду.

## Где лежат данные

| Что | Где |
| --- | --- |
| Звук, громкость, позиция, видимость | `%LocalAppData%\AntiStressPet\settings.json` |
| Журнал ошибок загрузки/сохранения | `%LocalAppData%\AntiStressPet\errors.log` |
| Текущее состояние (сидит / бегает / спит) | Только в памяти — после запуска снова «сидит» |
| Спрайты | папка `Assets/` в репозитории |

Быстрый путь к файлу: `Win + R` → `%LocalAppData%\AntiStressPet`

## Архитектура

```
View            MainWindow.xaml / .cs     спрайты, таймеры отрисовки, мышь
ViewModel       ViewModels/PetViewModel   состояния, простой, Save()
Model           Models/AppSettings        JSON на диск
```

Паттерн MVVM: поведение питомца не смешано с XAML-отрисовкой. Пути к файлу настроек и значения по умолчанию вынесены в `const`.

## Структура репозитория

```
AntiStressPet/
├── Assets/                 спрайты PNG и иконка
├── Docs/
│   └── ТЗ_AntiStressPet.docx
├── Models/
│   └── AppSettings.cs      сохранение настроек
├── ViewModels/
│   └── PetViewModel.cs     логика состояний
├── MainWindow.xaml[.cs]    прозрачное окно-View
├── App.xaml[.cs]
├── PetState.cs             Sit, Run, Sleep, Dragged, Falling, ClickReact
├── LICENSE
└── README.md
```

## Документы

- [Техническое задание](Docs/ТЗ_AntiStressPet.docx)

## План работ

- [x] Каркас WPF
- [x] Состояния питомца
- [x] Сохранение настроек
- [x] Спрайты
- [x] MVVM, константы, XML-комментарии, диагностика ошибок
- [ ] Звуки
- [ ] Иконка в трее
- [ ] Окно настроек
- [ ] Перетаскивание и падение
- [ ] Руководство пользователя

## Лицензия

MIT — см. [LICENSE](LICENSE).
