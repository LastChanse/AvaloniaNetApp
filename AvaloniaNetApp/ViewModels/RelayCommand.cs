using System;
using System.Windows.Input;

namespace AvaloniaNetApp.ViewModels;

/// <summary>
/// Простая реализация интерфейса <see cref="ICommand"/>, аналогичная RelayCommand из MVVM-фреймворков.
/// Позволяет привязывать команды в ViewModel к элементам управления в Avalonia без использования внешних библиотек.
/// </summary>
/// <remarks>
/// В отличие от WPF, Avalonia не использует <see cref="CommandManager"/> для автоматического опроса CanExecute.
/// Поэтому для обновления состояния команды (например, активности кнопки) необходимо вручную вызывать 
/// <see cref="RaiseCanExecuteChanged"/> после изменения условий выполнения команды.
/// </remarks>
/// <example>
/// <code>
/// // Простая команда без условия выполнения
/// public ICommand SaveCommand => new RelayCommand(_ => Save());
/// 
/// // Команда с условием
/// public ICommand DeleteCommand => new RelayCommand(
///     _ => DeleteSelectedItem(),
///     _ => SelectedItem != null);
/// 
/// // Обновление состояния команды после изменения свойства
/// private SomeType? _selectedItem;
/// public SomeType? SelectedItem
/// {
///     get => _selectedItem;
///     set
///     {
///         this.RaiseAndSetIfChanged(ref _selectedItem, value);
///         ((RelayCommand)DeleteCommand).RaiseCanExecuteChanged();
///     }
/// }
/// </code>
/// </example>
public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    /// <summary>
    /// Инициализирует новый экземпляр команды.
    /// </summary>
    /// <param name="execute">Делегат, выполняющий логику команды.</param>
    /// <param name="canExecute">Опциональный делегат, определяющий, может ли команда выполняться в текущем состоянии.</param>
    /// <exception cref="ArgumentNullException">Выбрасывается, если <paramref name="execute"/> равен null.</exception>
    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Определяет, может ли команда выполняться в текущем состоянии.
    /// </summary>
    /// <param name="parameter">Параметр команды.</param>
    /// <returns>true, если команда может быть выполнена; иначе false.</returns>
    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;

    /// <summary>
    /// Выполняет логику команды.
    /// </summary>
    /// <param name="parameter">Параметр команды.</param>
    public void Execute(object? parameter) => _execute(parameter);

    /// <summary>
    /// Событие, уведомляющее о возможном изменении состояния команды.
    /// В Avalonia оно не вызывается автоматически, поэтому требуется ручное уведомление.
    /// </summary>
    public event EventHandler? CanExecuteChanged;

    /// <summary>
    /// Вручную вызывает событие <see cref="CanExecuteChanged"/>, уведомляя UI об изменении состояния команды.
    /// </summary>
    /// <remarks>
    /// Вызывайте этот метод всякий раз, когда изменяются условия, влияющие на результат <see cref="CanExecute"/>.
    /// </remarks>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}