namespace AntiStressPet;

/// <summary>
/// Логические состояния настольного питомца.
/// Переходы задаёт <see cref="ViewModels.PetViewModel"/>, отрисовку выполняет View.
/// </summary>
public enum PetState
{
    /// <summary>Сидение на месте: покачивание и «дыхание».</summary>
    Sit,

    /// <summary>Бег к случайной точке рабочего стола.</summary>
    Run,

    /// <summary>Сон после простоя или по команде из меню.</summary>
    Sleep,

    /// <summary>Перетаскивание зажатой левой кнопкой мыши.</summary>
    Dragged,

    /// <summary>Падение вниз после отпускания.</summary>
    Falling,

    /// <summary>Короткая реакция на клик.</summary>
    ClickReact
}
