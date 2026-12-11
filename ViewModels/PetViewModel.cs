using System.ComponentModel;
using System.Runtime.CompilerServices;
using AntiStressPet.Models;

namespace AntiStressPet.ViewModels;

/// <summary>
/// ViewModel питомца (MVVM): состояние, простой, видимость и сохранение настроек.
/// Окно <see cref="MainWindow"/> остаётся View — там спрайты, анимации и мышь.
/// </summary>
public sealed class PetViewModel : INotifyPropertyChanged
{
    /// <summary>Через сколько минут бездействия питомец засыпает.</summary>
    public const int SleepIdleMinutes = 5;

    /// <summary>Порог в пикселях, после которого клик считается перетаскиванием.</summary>
    public const double DragThreshold = 6;

    private PetState _state = PetState.Sit;

    /// <summary>Создаёт ViewModel с уже загруженными настройками.</summary>
    public PetViewModel(AppSettings settings)
    {
        Settings = settings;
        LastInteraction = DateTime.Now;
    }

    /// <inheritdoc />
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Настройки, которые пишутся в settings.json.</summary>
    public AppSettings Settings { get; }

    /// <summary>Текущее логическое состояние питомца.</summary>
    public PetState State
    {
        get => _state;
        private set
        {
            if (_state == value)
                return;
            _state = value;
            OnPropertyChanged();
        }
    }

    /// <summary>Момент последнего действия пользователя (клик, перетаскивание).</summary>
    public DateTime LastInteraction { get; private set; }

    /// <summary>
    /// Меняет состояние. Повторный переход в Sit/Run разрешён, чтобы заново запустить анимацию.
    /// </summary>
    /// <returns>true, если View должен обновить отрисовку.</returns>
    public bool ChangeState(PetState next)
    {
        if (State == next && next is not PetState.Sit and not PetState.Run)
            return false;

        _state = next;
        OnPropertyChanged(nameof(State));
        return true;
    }

    /// <summary>Фиксирует действие пользователя и сбрасывает отсчёт до сна.</summary>
    public void TouchInteraction()
    {
        LastInteraction = DateTime.Now;
        OnPropertyChanged(nameof(LastInteraction));
    }

    /// <summary>Пора ли уходить в сон из‑за простоя.</summary>
    public bool ShouldSleepFromIdle()
    {
        if (State is PetState.Dragged or PetState.Falling)
            return false;

        return State != PetState.Sleep
               && (DateTime.Now - LastInteraction).TotalMinutes >= SleepIdleMinutes;
    }

    /// <summary>
    /// Случайный переход сидит ↔ бегает. null — состояние не менять
    /// (сон, перетаскивание, реакция на клик).
    /// </summary>
    public PetState? NextIdleBehavior(Random rng)
    {
        if (State is PetState.Dragged or PetState.Falling or PetState.ClickReact or PetState.Sleep)
            return null;

        if (State == PetState.Sit && rng.NextDouble() < 0.55)
            return PetState.Run;

        if (State == PetState.Run && rng.NextDouble() < 0.25)
            return PetState.Sit;

        return null;
    }

    /// <summary>Включает или выключает звук и сразу сохраняет настройку.</summary>
    public void ToggleSound()
    {
        Settings.SoundEnabled = !Settings.SoundEnabled;
        Settings.Save();
        OnPropertyChanged(nameof(Settings));
    }

    /// <summary>Показать или спрятать питомца и сохранить флаг.</summary>
    public void SetVisible(bool visible)
    {
        Settings.PetVisible = visible;
        Settings.Save();
        OnPropertyChanged(nameof(Settings));
    }

    /// <summary>Запоминает координаты окна перед записью на диск.</summary>
    public void RememberPosition(double left, double top)
    {
        Settings.LastLeft = left;
        Settings.LastTop = top;
    }

    /// <summary>Пишет settings.json на диск.</summary>
    public void Persist() => Settings.Save();

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
