using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using AntiStressPet.Models;
using AntiStressPet.Services;
using AntiStressPet.ViewModels;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;
using Point = System.Windows.Point;

namespace AntiStressPet;

/// <summary>
/// View питомца: прозрачное окно без рамки, спрайты и анимации WPF.
/// Логика состояний и настроек живёт в <see cref="PetViewModel"/>.
/// AllowsTransparency и WindowStyle=None нужны, чтобы кот был без фона поверх окон.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Отступ от краёв рабочей области (не заезжать под панель задач / края экрана).</summary>
    private const double EdgeMargin = 8;

    private readonly PetViewModel _vm;
    private readonly SoundService _sound;
    private TrayService? _tray;

    private readonly DispatcherTimer _behaviorTimer;
    private readonly DispatcherTimer _frameTimer;
    private readonly DispatcherTimer _idleTimer;
    private readonly DispatcherTimer _runTimer;
    private readonly Random _rng = new();

    private PetState State => _vm.State;
    private int _frameIndex;
    private bool _facingRight = true;
    private bool _pressing;
    private bool _dragging;
    private Point _pressPoint;
    private Point _dragOffset;
    private double _fallVelocity;
    private double _runTargetX;
    private double _runTargetY;
    private bool _exiting;

    private readonly Dictionary<string, BitmapImage[]> _sprites = new();

    private Storyboard? _activeStoryboard;

    public MainWindow()
    {
        InitializeComponent();

        _vm = new PetViewModel(AppSettings.Load());
        DataContext = _vm;
        _sound = new SoundService(_vm.Settings);
        LoadSprites();

        _behaviorTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        _behaviorTimer.Tick += BehaviorTimer_Tick;

        _frameTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _frameTimer.Tick += FrameTimer_Tick;

        _idleTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        _idleTimer.Tick += IdleTimer_Tick;

        _runTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _runTimer.Tick += RunTimer_Tick;

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        LocationChanged += (_, _) =>
        {
            if (State is not PetState.Dragged and not PetState.Falling and not PetState.Run)
                ClampToWorkArea(flipAtEdge: false);
        };
        SourceInitialized += (_, _) => ApplyClickThroughSafety();
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        PositionPetInitially();
        ClampToWorkArea(flipAtEdge: false);
        UpdateSoundMenuHeader();

        _tray = new TrayService(
            _vm.Settings,
            ShowPet,
            HidePet,
            OpenSettings,
            ExitApp,
            ToggleSound);

        SetState(PetState.Sit);
        _behaviorTimer.Start();
        _frameTimer.Start();
        _idleTimer.Start();

        if (!_vm.Settings.PetVisible)
            Hide();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        PersistPosition();
        _vm.Persist();
        _behaviorTimer.Stop();
        _frameTimer.Stop();
        _idleTimer.Stop();
        _runTimer.Stop();
        StopStoryboards();
        _tray?.Dispose();
        _sound.Dispose();
        if (!_exiting)
            System.Windows.Application.Current.Shutdown();
    }

    private void ApplyClickThroughSafety()
    {
        // Keep window interactive on pet only; transparent areas already pass clicks with AllowsTransparency.
    }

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

    private void PositionPetInitially()
    {
        var area = GetWorkArea();
        var maxLeft = area.Right - Width;
        var maxTop = area.Bottom - Height;
        if (!double.IsNaN(_vm.Settings.LastLeft) && !double.IsNaN(_vm.Settings.LastTop))
        {
            Left = Clamp(area.Left, maxLeft, _vm.Settings.LastLeft);
            Top = Clamp(area.Top, maxTop, _vm.Settings.LastTop);
        }
        else
        {
            Left = area.Left + Math.Max(0, area.Width - Width) * 0.55;
            Top = maxTop;
        }
    }

    /// <summary>
    /// Рабочая область текущего монитора в DIP (WPF), без панели задач.
    /// </summary>
    private Rect GetWorkArea()
    {
        Drawing.Rectangle wa;

        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                // Центр окна в физических пикселях → монитор под питомцем.
                var centerDip = new Point(Left + Width / 2, Top + Height / 2);
                var centerPx = DipToDevice(centerDip);
                var screen = Forms.Screen.FromPoint(new Drawing.Point(
                    (int)Math.Round(centerPx.X),
                    (int)Math.Round(centerPx.Y)));
                wa = screen.WorkingArea;
            }
            else
            {
                wa = Forms.Screen.PrimaryScreen?.WorkingArea
                     ?? new Drawing.Rectangle(0, 0, 1920, 1080);
            }
        }
        catch
        {
            // Fallback: SystemParameters уже в DIP.
            var sp = SystemParameters.WorkArea;
            return InflateMargin(sp);
        }

        var topLeft = DeviceToDip(new Point(wa.Left, wa.Top));
        var bottomRight = DeviceToDip(new Point(wa.Right, wa.Bottom));
        var area = new Rect(topLeft, bottomRight);
        return InflateMargin(area);
    }

    private static Rect InflateMargin(Rect area)
    {
        if (area.Width <= EdgeMargin * 2 || area.Height <= EdgeMargin * 2)
            return area;

        return new Rect(
            area.Left + EdgeMargin,
            area.Top + EdgeMargin,
            area.Width - EdgeMargin * 2,
            area.Height - EdgeMargin * 2);
    }

    private Point DeviceToDip(Point devicePoint)
    {
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget == null)
        {
            // Ещё не привязаны к HWND — грубая оценка через системный DPI.
            var dpi = VisualTreeHelper.GetDpi(this);
            return new Point(devicePoint.X * 96.0 / dpi.PixelsPerInchX,
                             devicePoint.Y * 96.0 / dpi.PixelsPerInchY);
        }

        return source.CompositionTarget.TransformFromDevice.Transform(devicePoint);
    }

    private Point DipToDevice(Point dipPoint)
    {
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget == null)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            return new Point(dipPoint.X * dpi.PixelsPerInchX / 96.0,
                             dipPoint.Y * dpi.PixelsPerInchY / 96.0);
        }

        return source.CompositionTarget.TransformToDevice.Transform(dipPoint);
    }

    private static double Clamp(double min, double max, double value)
    {
        if (max < min) return min;
        return Math.Max(min, Math.Min(max, value));
    }

    private void TouchInteraction()
    {
        _vm.TouchInteraction();
        if (State == PetState.Sleep)
            WakeFromSleep(playSound: false);
    }

    #region State machine

    private void SetState(PetState next)
    {
        if (!_vm.ChangeState(next))
            return;

        _frameIndex = 0;
        StopStoryboards();
        Opacity = 1;

        switch (next)
        {
            case PetState.Sit:
                _sound.StopLoop();
                PetImage.RenderTransformOrigin = new Point(0.5, 1.0);
                PetShadow.Opacity = 0.45;
                ApplySprite("sit");
                StartSitAnimation();
                break;
            case PetState.Run:
                PetImage.RenderTransformOrigin = new Point(0.5, 1.0);
                PetShadow.Opacity = 0.45;
                ApplySprite("run");
                PickRunTarget();
                StartRunAnimation();
                _runTimer.Start();
                _sound.StartRunLoop(); // звук когда бегает
                break;
            case PetState.Sleep:
                PetImage.RenderTransformOrigin = new Point(0.5, 1.0);
                PetShadow.Opacity = 0.35;
                ApplySprite("sleep");
                StartSleepAnimation();
                _sound.StartSleepLoop(); // звук когда спит
                break;
            case PetState.Dragged:
                _sound.StopLoop();
                PetImage.RenderTransformOrigin = new Point(0.5, 0.5);
                PetShadow.Opacity = 0.3;
                ApplySprite("jump");
                StartDragAnimation();
                break;
            case PetState.Falling:
                _sound.StopLoop();
                // Центр вращения — середина спрайта, иначе кувырок уходит за край окна.
                PetImage.RenderTransformOrigin = new Point(0.5, 0.5);
                PetShadow.Opacity = 0; // тень при вращении даёт мерцание/пропадание
                ApplySprite("jump");
                StartFallVisual();
                _fallVelocity = 0;
                _runTimer.Start();
                break;
            case PetState.ClickReact:
                _sound.StopLoop();
                PetImage.RenderTransformOrigin = new Point(0.5, 1.0);
                PetShadow.Opacity = 0.45;
                ApplySprite("click");
                StartClickReactAnimation();
                break;
        }
    }

    private void ApplySprite(string key)
    {
        if (!_sprites.TryGetValue(key, out var frames))
            return;

        PetImage.Source = frames[_frameIndex % frames.Length];
        ApplyFacingScale();
    }

    private void ApplyFacingScale()
    {
        // Horizontal flip via ScaleTransform (разворот у края).
        ScaleTx.ScaleX = _facingRight ? 1.0 : -1.0;
    }

    private void FrameTimer_Tick(object? sender, EventArgs e)
    {
        var key = State switch
        {
            PetState.Sit => "sit",
            PetState.Run => "run",
            PetState.Sleep => "sleep",
            PetState.Dragged => "jump",
            PetState.Falling => "jump",
            PetState.ClickReact => "click",
            _ => "sit"
        };

        if (!_sprites.TryGetValue(key, out var frames))
            return;

        if (State == PetState.Falling)
        {
            // Один кадр на всё падение — без смены ScaleX, чтобы не мигало.
            PetImage.Source = frames[Math.Min(1, frames.Length - 1)];
            return;
        }

        _frameIndex = (_frameIndex + 1) % frames.Length;
        PetImage.Source = frames[_frameIndex];
        ApplyFacingScale();
    }

    private void BehaviorTimer_Tick(object? sender, EventArgs e)
    {
        var next = _vm.NextIdleBehavior(_rng);
        if (next == PetState.Sit)
        {
            _runTimer.Stop();
            SetState(PetState.Sit);
        }
        else if (next == PetState.Run)
        {
            SetState(PetState.Run);
        }
    }

    private void IdleTimer_Tick(object? sender, EventArgs e)
    {
        if (_vm.ShouldSleepFromIdle())
        {
            _runTimer.Stop();
            SetState(PetState.Sleep);
        }
    }

    #endregion

    #region Animations (WPF Storyboards / transforms)

    private void StopStoryboards()
    {
        _activeStoryboard?.Stop(PetImage);
        _activeStoryboard = null;

        RotateTx.BeginAnimation(RotateTransform.AngleProperty, null);
        SkewTx.BeginAnimation(SkewTransform.AngleXProperty, null);
        TranslateTx.BeginAnimation(TranslateTransform.XProperty, null);
        TranslateTx.BeginAnimation(TranslateTransform.YProperty, null);
        ScaleTx.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        ScaleTx.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        BeginAnimation(OpacityProperty, null);

        RotateTx.Angle = 0;
        SkewTx.AngleX = 0;
        SkewTx.AngleY = 0;
        TranslateTx.X = 0;
        TranslateTx.Y = 0;
        ScaleTx.ScaleY = 1;
        ScaleTx.ScaleX = _facingRight ? 1 : -1;
        Opacity = 1;
    }

    private void StartSitAnimation()
    {
        // Breathing (Scale + Translate) + soft Skew + slight Rotate — Sine easing.
        var sb = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        var breatheY = new DoubleAnimationUsingKeyFrames();
        breatheY.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        breatheY.KeyFrames.Add(new EasingDoubleKeyFrame(-3, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.1)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        breatheY.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.2)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        Storyboard.SetTarget(breatheY, TranslateTx);
        Storyboard.SetTargetProperty(breatheY, new PropertyPath(TranslateTransform.YProperty));

        var scaleY = new DoubleAnimationUsingKeyFrames();
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame(1.05, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.1)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        scaleY.KeyFrames.Add(new EasingDoubleKeyFrame(1.0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(2.2)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        Storyboard.SetTarget(scaleY, ScaleTx);
        Storyboard.SetTargetProperty(scaleY, new PropertyPath(ScaleTransform.ScaleYProperty));

        var skew = new DoubleAnimation(-4, 4, TimeSpan.FromSeconds(1.4))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(skew, SkewTx);
        Storyboard.SetTargetProperty(skew, new PropertyPath(SkewTransform.AngleXProperty));

        var rock = new DoubleAnimation(-3, 3, TimeSpan.FromSeconds(1.6))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(rock, RotateTx);
        Storyboard.SetTargetProperty(rock, new PropertyPath(RotateTransform.AngleProperty));

        sb.Children.Add(breatheY);
        sb.Children.Add(scaleY);
        sb.Children.Add(skew);
        sb.Children.Add(rock);
        _activeStoryboard = sb;
        sb.Begin(PetImage, true);
    }

    private void StartRunAnimation()
    {
        // Tilt while running + step bounce.
        var sb = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };

        var tilt = new DoubleAnimation(_facingRight ? 8 : -8, _facingRight ? 4 : -4, TimeSpan.FromMilliseconds(180))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(tilt, RotateTx);
        Storyboard.SetTargetProperty(tilt, new PropertyPath(RotateTransform.AngleProperty));

        var step = new DoubleAnimationUsingKeyFrames();
        step.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        step.KeyFrames.Add(new EasingDoubleKeyFrame(-6, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(120)))
        {
            EasingFunction = new BounceEase { Bounces = 1, Bounciness = 4, EasingMode = EasingMode.EaseOut }
        });
        step.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(240))));
        Storyboard.SetTarget(step, TranslateTx);
        Storyboard.SetTargetProperty(step, new PropertyPath(TranslateTransform.YProperty));

        var stretch = new DoubleAnimation(1.0, 1.08, TimeSpan.FromMilliseconds(140))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 6, EasingMode = EasingMode.EaseOut }
        };
        Storyboard.SetTarget(stretch, ScaleTx);
        Storyboard.SetTargetProperty(stretch, new PropertyPath(ScaleTransform.ScaleYProperty));

        sb.Children.Add(tilt);
        sb.Children.Add(step);
        sb.Children.Add(stretch);
        _activeStoryboard = sb;
        sb.Begin(PetImage, true);
    }

    private void StartSleepAnimation()
    {
        // Плавное засыпание через Opacity + сжатие ScaleTransform.
        var fade = new DoubleAnimation(1, 0.82, TimeSpan.FromSeconds(1.2))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        BeginAnimation(OpacityProperty, fade);

        var sb = new Storyboard();

        var shrink = new DoubleAnimation(1, 0.88, TimeSpan.FromSeconds(1.4))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(shrink, ScaleTx);
        Storyboard.SetTargetProperty(shrink, new PropertyPath(ScaleTransform.ScaleYProperty));

        var breathe = new DoubleAnimationUsingKeyFrames { RepeatBehavior = RepeatBehavior.Forever };
        breathe.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        breathe.KeyFrames.Add(new EasingDoubleKeyFrame(-2, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(1.6)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        breathe.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(3.2)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        Storyboard.SetTarget(breathe, TranslateTx);
        Storyboard.SetTargetProperty(breathe, new PropertyPath(TranslateTransform.YProperty));

        sb.Children.Add(shrink);
        sb.Children.Add(breathe);
        _activeStoryboard = sb;
        sb.Begin(PetImage, true);
    }

    private void StartDragAnimation()
    {
        var sb = new Storyboard { RepeatBehavior = RepeatBehavior.Forever };
        var wobble = new DoubleAnimation(-12, 12, TimeSpan.FromMilliseconds(220))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 4 }
        };
        Storyboard.SetTarget(wobble, RotateTx);
        Storyboard.SetTargetProperty(wobble, new PropertyPath(RotateTransform.AngleProperty));

        var skew = new DoubleAnimation(-8, 8, TimeSpan.FromMilliseconds(260))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        };
        Storyboard.SetTarget(skew, SkewTx);
        Storyboard.SetTargetProperty(skew, new PropertyPath(SkewTransform.AngleXProperty));

        sb.Children.Add(wobble);
        sb.Children.Add(skew);
        _activeStoryboard = sb;
        sb.Begin(PetImage, true);
    }

    private void StartFallVisual()
    {
        // Плавный кувырок вокруг центра (не обрезается окном 280×280).
        var dir = _facingRight ? 1.0 : -1.0;
        var spin = new DoubleAnimationUsingKeyFrames
        {
            RepeatBehavior = RepeatBehavior.Forever
        };
        spin.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        spin.KeyFrames.Add(new EasingDoubleKeyFrame(dir * 120, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(280)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        spin.KeyFrames.Add(new EasingDoubleKeyFrame(dir * 240, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(560)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        spin.KeyFrames.Add(new EasingDoubleKeyFrame(dir * 360, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(840)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        });
        RotateTx.BeginAnimation(RotateTransform.AngleProperty, spin);
    }

    private void StartClickReactAnimation()
    {
        var sb = new Storyboard();
        sb.Completed += (_, _) =>
        {
            if (State == PetState.ClickReact)
                SetState(PetState.Sit);
        };

        var hop = new DoubleAnimationUsingKeyFrames();
        hop.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        hop.KeyFrames.Add(new EasingDoubleKeyFrame(-18, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(160)))
        {
            EasingFunction = new BounceEase { Bounces = 2, Bounciness = 3, EasingMode = EasingMode.EaseOut }
        });
        hop.KeyFrames.Add(new EasingDoubleKeyFrame(0, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(420)))
        {
            EasingFunction = new BounceEase { Bounces = 2, Bounciness = 5, EasingMode = EasingMode.EaseOut }
        });
        Storyboard.SetTarget(hop, TranslateTx);
        Storyboard.SetTargetProperty(hop, new PropertyPath(TranslateTransform.YProperty));

        var squash = new DoubleAnimation(1, 1.15, TimeSpan.FromMilliseconds(160))
        {
            AutoReverse = true,
            EasingFunction = new ElasticEase { Oscillations = 1, Springiness = 5 }
        };
        Storyboard.SetTarget(squash, ScaleTx);
        Storyboard.SetTargetProperty(squash, new PropertyPath(ScaleTransform.ScaleYProperty));

        sb.Children.Add(hop);
        sb.Children.Add(squash);
        _activeStoryboard = sb;
        sb.Begin(PetImage, true);
    }

    private void WakeFromSleep(bool playSound)
    {
        var fade = new DoubleAnimation(Opacity, 1, TimeSpan.FromMilliseconds(350))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
        };
        BeginAnimation(OpacityProperty, fade);
        SetState(PetState.Sit);
        if (playSound)
            _sound.PlayClick(); // звук когда тыкаешь
    }

    #endregion

    #region Movement

    private void PickRunTarget()
    {
        var area = GetWorkArea();
        var spanX = Math.Max(0, area.Width - Width);
        var spanY = Math.Max(0, area.Height - Height);
        _runTargetX = area.Left + _rng.NextDouble() * spanX;
        _runTargetY = area.Top + _rng.NextDouble() * spanY;
        UpdateFacing(_runTargetX >= Left);
    }

    private void UpdateFacing(bool right)
    {
        if (_facingRight == right)
            return;
        _facingRight = right;
        ApplyFacingScale();
    }

    private void RunTimer_Tick(object? sender, EventArgs e)
    {
        if (State == PetState.Run)
        {
            const double speed = 2.6;
            var dx = _runTargetX - Left;
            var dy = _runTargetY - Top;
            var dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < 4)
            {
                _runTimer.Stop();
                SetState(PetState.Sit);
                return;
            }

            Left += dx / dist * speed;
            Top += dy / dist * speed;
            UpdateFacing(dx >= 0);
            ClampToWorkArea(flipAtEdge: true);
        }
        else if (State == PetState.Falling)
        {
            _fallVelocity += 0.85; // gravity
            Top += _fallVelocity;
            ClampToWorkArea(flipAtEdge: false);

            var area = GetWorkArea();
            var floor = area.Bottom - Height;
            if (Top >= floor - 0.5)
            {
                Top = floor;
                _runTimer.Stop();
                RotateTx.BeginAnimation(RotateTransform.AngleProperty, null);
                RotateTx.Angle = 0;
                // Сначала смена состояния (StopLoop), потом удар — каналы разные, но порядок надёжнее.
                SetState(PetState.Sit);
                _sound.PlayLand(); // звук падения и удара (6 сек)
            }
        }
    }

    private void ClampToWorkArea(bool flipAtEdge)
    {
        var area = GetWorkArea();
        var left = area.Left;
        var top = area.Top;
        var right = Math.Max(left, area.Right - ActualWidth);
        var bottom = Math.Max(top, area.Bottom - ActualHeight);

        if (Left < left)
        {
            Left = left;
            if (flipAtEdge) UpdateFacing(true);
        }
        else if (Left > right)
        {
            Left = right;
            if (flipAtEdge) UpdateFacing(false);
        }

        if (Top < top) Top = top;
        else if (Top > bottom) Top = bottom;
    }

    #endregion

    #region Mouse

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _pressing = true;
        _dragging = false;
        _pressPoint = e.GetPosition(this);
        // PointToScreen — физические пиксели; Left/Top — DIP.
        var screenDip = DeviceToDip(PointToScreen(_pressPoint));
        _dragOffset = new Point(screenDip.X - Left, screenDip.Y - Top);
        CaptureMouse();
        e.Handled = true;
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_pressing || e.LeftButton != MouseButtonState.Pressed)
            return;

        var pos = e.GetPosition(this);
        var dx = pos.X - _pressPoint.X;
        var dy = pos.Y - _pressPoint.Y;

        if (!_dragging && Math.Sqrt(dx * dx + dy * dy) >= PetViewModel.DragThreshold)
        {
            _dragging = true;
            TouchInteraction();
            _runTimer.Stop();
            SetState(PetState.Dragged);
        }

        if (_dragging)
        {
            var screenDip = DeviceToDip(PointToScreen(pos));
            // "Летит за курсором"
            Left = screenDip.X - _dragOffset.X;
            Top = screenDip.Y - _dragOffset.Y;
            ClampToWorkArea(flipAtEdge: false);
        }
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_pressing)
            return;

        _pressing = false;
        ReleaseMouseCapture();

        if (_dragging)
        {
            _dragging = false;
            TouchInteraction();
            SetState(PetState.Falling);
        }
        else
        {
            // Click
            TouchInteraction();
            if (State == PetState.Sleep)
            {
                WakeFromSleep(playSound: true);
            }
            else
            {
                _runTimer.Stop();
                SetState(PetState.ClickReact);
                _sound.PlayClick(); // звук когда тыкаешь — сразу, отдельный канал
            }
        }

        e.Handled = true;
    }

    private void Window_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        UpdateSoundMenuHeader();
        // ContextMenu opens automatically via Window.ContextMenu.
    }

    #endregion

    #region Menus / tray

    private void UpdateSoundMenuHeader()
    {
        if (MenuSound != null)
            MenuSound.Header = _vm.Settings.SoundEnabled ? "Звук: выкл" : "Звук: вкл";
    }

    private void MenuHide_Click(object sender, RoutedEventArgs e) => HidePet();

    private void MenuSleep_Click(object sender, RoutedEventArgs e)
    {
        if (State is PetState.Dragged or PetState.Falling)
            return;
        _runTimer.Stop();
        SetState(PetState.Sleep);
    }

    private void MenuSound_Click(object sender, RoutedEventArgs e)
    {
        ToggleSound();
        UpdateSoundMenuHeader();
    }

    private void MenuSettings_Click(object sender, RoutedEventArgs e) => OpenSettings();

    private void MenuExit_Click(object sender, RoutedEventArgs e) => ExitApp();

    private void ShowPet()
    {
        _vm.SetVisible(true);
        Show();
        Topmost = true;
        _tray?.RebuildMenu();
    }

    private void HidePet()
    {
        _vm.SetVisible(false);
        Hide();
        _tray?.RebuildMenu();
    }

    private void ToggleSound()
    {
        _vm.ToggleSound();
        UpdateSoundMenuHeader();
        _tray?.RebuildMenu();
    }

    private void OpenSettings()
    {
        var dlg = new SettingsWindow(_vm.Settings) { Owner = IsVisible ? this : null };
        if (dlg.ShowDialog() == true)
        {
            UpdateSoundMenuHeader();
            _tray?.RebuildMenu();
        }
    }

    private void ExitApp()
    {
        if (_exiting) return;
        _exiting = true;
        PersistPosition();
        _vm.Persist();
        System.Windows.Application.Current.Shutdown();
    }

    private void PersistPosition()
    {
        _vm.RememberPosition(Left, Top);
    }

    #endregion
}
