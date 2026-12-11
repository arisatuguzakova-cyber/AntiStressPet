using AntiStressPet.Models;
using AntiStressPet.Services;

namespace AntiStressPet;

/// <summary>
/// Окно настроек: звук и громкость. После «Сохранить» пишет settings.json через <see cref="AppSettings.Save"/>.
/// </summary>
public partial class SettingsWindow : System.Windows.Window
{
    private readonly AppSettings _settings;

    /// <summary>Открывает форму с текущими значениями настроек.</summary>
    public SettingsWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        SoundEnabledCheck.IsChecked = settings.SoundEnabled;
        VolumeSlider.Value = settings.Volume;
        VolumeSlider.ValueChanged += (_, _) => UpdateVolumeLabel();
        UpdateVolumeLabel();
    }

    private void UpdateVolumeLabel()
    {
        VolumeLabel.Text = $"{(int)(VolumeSlider.Value * 100)}%";
    }

    private void TestSound_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        // Временно применяем галочку/громкость с формы и мяукаем.
        var prevEnabled = _settings.SoundEnabled;
        var prevVolume = _settings.Volume;
        _settings.SoundEnabled = SoundEnabledCheck.IsChecked == true;
        _settings.Volume = VolumeSlider.Value;

        using var sound = new SoundService(_settings);
        sound.PlayClick();

        _settings.SoundEnabled = prevEnabled;
        _settings.Volume = prevVolume;
    }

    private void Save_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        _settings.SoundEnabled = SoundEnabledCheck.IsChecked == true;
        _settings.Volume = VolumeSlider.Value;
        _settings.Save();
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, System.Windows.RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
