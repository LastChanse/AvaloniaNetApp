using System.Collections.Generic;
using ReactiveUI;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace AvaloniaNetApp.ViewModels;

/// <summary>
/// Базовый класс для всех ViewModel в приложении.
/// Наследуется от <see cref="ReactiveObject"/> (ReactiveUI) и дополнительно реализует 
/// классический интерфейс <see cref="INotifyPropertyChanged"/> вручную.
/// </summary>
/// <remarks>
/// Этот класс предоставляет удобные вспомогательные методы <see cref="SetProperty{T}"/> 
/// и <see cref="OnPropertyChanged"/> для реализации паттерна MVVM без использования 
/// атрибутов или Fody (например, [Reactive] или PropertyChanged.Fody).
/// 
/// Поскольку проект использует ReactiveUI, рекомендуется в большинстве случаев 
/// пользоваться методом <c>this.RaiseAndSetIfChanged</c> из <c>ReactiveObject</c>. 
/// Данные методы оставлены для совместимости или случаев, когда нужен более 
/// «классический» стиль INotifyPropertyChanged.
/// </remarks>
/// <example>
/// <code>
/// public class ExampleViewModel : ViewModelBase
/// {
///     private string _name = string.Empty;
///     
///     public string Name
///     {
///         get => _name;
///         set => SetProperty(ref _name, value);
///         // или: this.RaiseAndSetIfChanged(ref _name, value);
///     }
/// }
/// </code>
/// </example>
public class ViewModelBase : ReactiveObject, INotifyPropertyChanged
{
    /// <summary>
    /// Событие, уведомляющее об изменении свойства.
    /// Реализует интерфейс <see cref="INotifyPropertyChanged"/>.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Вызывает событие <see cref="PropertyChanged"/>.
    /// </summary>
    /// <param name="propertyName">
    /// Имя изменившегося свойства. 
    /// Автоматически определяется через <see cref="CallerMemberNameAttribute"/>.
    /// </param>
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Устанавливает значение поля и уведомляет об изменении свойства, 
    /// если новое значение отличается от текущего.
    /// </summary>
    /// <typeparam name="T">Тип свойства.</typeparam>
    /// <param name="field">Ссылка на поле, хранящее значение свойства.</param>
    /// <param name="value">Новое значение.</param>
    /// <param name="propertyName">
    /// Имя свойства. Автоматически определяется через <see cref="CallerMemberNameAttribute"/>.
    /// </param>
    /// <returns>
    /// <c>true</c> — если значение было изменено и уведомление отправлено; 
    /// <c>false</c> — если значение не изменилось.
    /// </returns>
    /// <remarks>
    /// Эквивалентно <c>this.RaiseAndSetIfChanged(ref field, value, propertyName)</c> 
    /// из ReactiveUI, но работает через классический <see cref="INotifyPropertyChanged"/>.
    /// </remarks>
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}