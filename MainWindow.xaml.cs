using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AntiStressPet.Models;
using AntiStressPet.ViewModels;

namespace AntiStressPet;

/// <summary>
/// View питомца: прозрачное окно, спрайты и таймеры отрисовки.
/// Логика состояний и настроек живёт в <see cref="PetViewModel"/> (MVVM).
/// </summary>
public partial class MainWindow : Window
{
    private readonly PetViewModel _vm;
    private readonly DispatcherTimer _behaviorTimer;
    private readonly DispatcherTimer _frameTimer;
    private readonly DispatcherTimer _idleTimer;
    private readonly Random _rng = new();
    private readonly Dictionary<string, BitmapImage[]> _sprites = new();

    private int _frameIndex;
    private bool _exiting;

    /// <summary>Создаёт окно и связывает его с ViewModel.</summary>
    public MainWindow()
    {
        InitializeComponent();

        _vm = new PetViewModel(AppSettings.Load());
        DataContext = _vm;
        LoadSprites();

        _behaviorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _behaviorTimer.Tick += BehaviorTimer_Tick;

        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _frameTimer.Tick += FrameTimer_Tick;

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _idleTimer.Tick += IdleTimer_Tick;

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        RestorePosition();
        ApplyState(_vm.State);
        _behaviorTimer.Start();
        _frameTimer.Start();
        _idleTimer.Start();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _vm.RememberPosition(Left, Top);
        _vm.Persist();
        _behaviorTimer.Stop();
        _frameTimer.Stop();
        _idleTimer.Stop();
        if (!_exiting)
            Application.Current.Shutdown();
    }

    /// <summary>Читает кадры sit/run/sleep/jump/click из ресурсов сборки.</summary>
    private void LoadSprites()
    {
        foreach (var key in new[] { "sit", "run", "sleep", "jump", "click" })
        {
            _sprites[key] =
            [
                LoadBitmap($"pack://application:,,,/Assets/{key}_0.png"),
                LoadBitmap($"pack://application:,,,/Assets/{key}_1.png")
            ];
        }
    }

    private static BitmapImage LoadBitmap(string packUri)
    {
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.UriSource = new Uri(packUri);
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.EndInit();
        bmp.Freeze();
        return bmp;
    }

    /// <summary>Ставит окно в сохранённую точку или в нижнюю часть рабочего стола.</summary>
    private void RestorePosition()
    {
        var area = SystemParameters.WorkArea;
        var maxLeft = area.Right - Width;
        var maxTop = area.Bottom - Height;
        if (!double.IsNaN(_vm.Settings.LastLeft) && !double.IsNaN(_vm.Settings.LastTop))
        {
            Left = Math.Max(area.Left, Math.Min(maxLeft, _vm.Settings.LastLeft));
            Top = Math.Max(area.Top, Math.Min(maxTop, _vm.Settings.LastTop));
        }
        else
        {
            Left = area.Left + Math.Max(0, area.Width - Width) * 0.55;
            Top = maxTop;
        }
    }

    /// <summary>Просит ViewModel сменить состояние и обновляет спрайт.</summary>
    private void ApplyState(PetState next)
    {
        if (!_vm.ChangeState(next))
            return;

        _frameIndex = 0;
        ShowSprite(SpriteKey(_vm.State));
    }

    private static string SpriteKey(PetState state) => state switch
    {
        PetState.Run => "run",
        PetState.Sleep => "sleep",
        PetState.Dragged or PetState.Falling => "jump",
        PetState.ClickReact => "click",
        _ => "sit"
    };

    private void ShowSprite(string key)
    {
        if (!_sprites.TryGetValue(key, out var frames))
            return;
        PetImage.Source = frames[_frameIndex % frames.Length];
    }

    private void FrameTimer_Tick(object? sender, EventArgs e)
    {
        if (!_sprites.TryGetValue(SpriteKey(_vm.State), out var frames))
            return;
        _frameIndex = (_frameIndex + 1) % frames.Length;
        PetImage.Source = frames[_frameIndex];
    }

    private void BehaviorTimer_Tick(object? sender, EventArgs e)
    {
        var next = _vm.NextIdleBehavior(_rng);
        if (next is PetState state)
            ApplyState(state);
    }

    private void IdleTimer_Tick(object? sender, EventArgs e)
    {
        if (_vm.ShouldSleepFromIdle())
            ApplyState(PetState.Sleep);
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _vm.TouchInteraction();
        if (_vm.State == PetState.Sleep)
        {
            ApplyState(PetState.Sit);
            return;
        }

        ApplyState(PetState.ClickReact);
        var back = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        back.Tick += (_, _) =>
        {
            back.Stop();
            if (_vm.State == PetState.ClickReact)
                ApplyState(PetState.Sit);
        };
        back.Start();
        e.Handled = true;
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
    }

    private void MenuExit_Click(object sender, RoutedEventArgs e)
    {
        _exiting = true;
        _vm.RememberPosition(Left, Top);
        _vm.Persist();
        Application.Current.Shutdown();
    }
}
