# AntiStressPet

Учебный проект — виртуальный питомец на WPF.

## Прогресс
- [x] Часть 1: каркас WPF
- [x] Часть 2: состояния питомца
- [x] Часть 3: сохранение настроек
- [x] Часть 4: спрайты питомца
- [x] Правки по замечаниям: константы, XML-комментарии, диагностика ошибок, MVVM (`PetViewModel`)
- [ ] Часть 5: звук
- [ ] Часть 6: трей
- [ ] Часть 7: окно настроек
- [ ] Часть 8: полное поведение (перетаскивание, падение, анимации)
- [ ] Часть 9: документация

## Архитектура (MVVM)
- **Model** — `Models/AppSettings.cs` (диск: `%LocalAppData%\AntiStressPet\settings.json`)
- **ViewModel** — `ViewModels/PetViewModel.cs` (состояния, простой, сохранение)
- **View** — `MainWindow.xaml` / `.cs` (прозрачное окно и спрайты)

Окно без рамки: `WindowStyle=None` и `AllowsTransparency=True`.

## Запуск
```powershell
dotnet run
```
