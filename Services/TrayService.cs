using System.Drawing;
using AntiStressPet.Models;

namespace AntiStressPet.Services;

/// <summary>
/// Иконка у часов Windows и контекстное меню (показать, звук, настройки, выход).
/// WinForms NotifyIcon используется, потому что у WPF нет встроенного трея.
/// </summary>
public sealed class TrayService : IDisposable
{
    private readonly System.Windows.Forms.NotifyIcon _notifyIcon;
    private readonly AppSettings _settings;
    private readonly Action _showPet;
    private readonly Action _hidePet;
    private readonly Action _openSettings;
    private readonly Action _exit;
    private readonly Action _toggleSound;

    /// <summary>Создаёт иконку трея и подключает действия меню.</summary>
    public TrayService(
        AppSettings settings,
        Action showPet,
        Action hidePet,
        Action openSettings,
        Action exit,
        Action toggleSound)
    {
        _settings = settings;
        _showPet = showPet;
        _hidePet = hidePet;
        _openSettings = openSettings;
        _exit = exit;
        _toggleSound = toggleSound;

        _notifyIcon = new System.Windows.Forms.NotifyIcon
        {
            Text = "Антистресс-питомец",
            Visible = true,
            Icon = LoadIcon()
        };

        _notifyIcon.DoubleClick += (_, _) => _showPet();
        RebuildMenu();
    }

    private static Icon LoadIcon()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/app.ico");
            var streamInfo = System.Windows.Application.GetResourceStream(uri);
            if (streamInfo != null)
                return new Icon(streamInfo.Stream);
        }
        catch
        {
            // fall through
        }

        return SystemIcons.Application;
    }

    /// <summary>Пересобирает пункты меню под текущие настройки.</summary>
    public void RebuildMenu()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();

        menu.Items.Add(_settings.PetVisible ? "Спрятать питомца" : "Показать питомца", null, (_, _) =>
        {
            if (_settings.PetVisible) _hidePet();
            else _showPet();
            RebuildMenu();
        });

        menu.Items.Add(_settings.SoundEnabled ? "Звук: выключить" : "Звук: включить", null, (_, _) =>
        {
            _toggleSound();
            RebuildMenu();
        });

        menu.Items.Add("Настройки…", null, (_, _) => _openSettings());
        menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => _exit());

        _notifyIcon.ContextMenuStrip = menu;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
