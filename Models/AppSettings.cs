using System.IO;
using System.Text.Json;
using System.Windows;

namespace AntiStressPet.Models;

/// <summary>
/// Настройки приложения, которые сохраняются на диск и не сбрасываются после выхода
/// или выключения ноутбука. Текущее поведение питомца (сидит / бегает / спит) сюда не входит.
/// </summary>
public sealed class AppSettings
{
    /// <summary>Имя папки в %LocalAppData%.</summary>
    private const string SettingsFolderName = "AntiStressPet";

    /// <summary>Имя файла настроек.</summary>
    private const string SettingsFileName = "settings.json";

    /// <summary>Имя файла журнала ошибок рядом с настройками.</summary>
    private const string ErrorLogFileName = "errors.log";

    /// <summary>Громкость по умолчанию (0…1).</summary>
    public const double DefaultVolume = 0.7;

    /// <summary>Звук включён при первом запуске.</summary>
    public const bool DefaultSoundEnabled = true;

    /// <summary>Питомец виден при первом запуске.</summary>
    public const bool DefaultPetVisible = true;

    /// <summary>Включён ли звук.</summary>
    public bool SoundEnabled { get; set; } = DefaultSoundEnabled;

    /// <summary>Громкость от 0 до 1.</summary>
    public double Volume { get; set; } = DefaultVolume;

    /// <summary>Последняя позиция окна по X (DIP). NaN — позиция ещё не сохранялась.</summary>
    public double LastLeft { get; set; } = double.NaN;

    /// <summary>Последняя позиция окна по Y (DIP).</summary>
    public double LastTop { get; set; } = double.NaN;

    /// <summary>Показан ли питомец (false — спрятан в трей).</summary>
    public bool PetVisible { get; set; } = DefaultPetVisible;

    /// <summary>Папка настроек: %LocalAppData%\AntiStressPet.</summary>
    public static string FolderPath =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            SettingsFolderName);

    /// <summary>Полный путь к settings.json.</summary>
    public static string FilePath => Path.Combine(FolderPath, SettingsFileName);

    private static string LogPath => Path.Combine(FolderPath, ErrorLogFileName);

    /// <summary>
    /// Читает настройки с диска. Если файла нет — значения по умолчанию.
    /// При повреждённом файле показывает предупреждение и пишет запись в errors.log.
    /// </summary>
    public static AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new AppSettings();

            var json = File.ReadAllText(FilePath);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch (Exception ex)
        {
            ReportError("Не удалось загрузить настройки. Будут использованы значения по умолчанию.", ex);
            return new AppSettings();
        }
    }

    /// <summary>
    /// Записывает текущие настройки в JSON. При ошибке показывает предупреждение
    /// и пишет причину в errors.log, чтобы сбой не оставался «тихим».
    /// </summary>
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(FolderPath);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(FilePath, json);
        }
        catch (Exception ex)
        {
            ReportError("Не удалось сохранить настройки.", ex);
        }
    }

    /// <summary>Пишет ошибку в журнал и показывает MessageBox.</summary>
    private static void ReportError(string title, Exception ex)
    {
        try
        {
            Directory.CreateDirectory(FolderPath);
            File.AppendAllText(
                LogPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {title}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch
        {
            // Журнал недоступен — всё равно пытаемся показать окно.
        }

        try
        {
            MessageBox.Show(
                $"{title}{Environment.NewLine}{Environment.NewLine}{ex.Message}",
                "Антистресс-питомец",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch
        {
            // Если UI ещё не готов, ошибка уже есть в журнале.
        }
    }
}
