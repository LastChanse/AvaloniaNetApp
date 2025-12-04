using System;
using Avalonia;
using Avalonia.Data.Converters;
using AvaloniaNetApp.Models;

namespace AvaloniaNetApp.ViewModels;

/// <summary>
/// Конвертер для преобразования узла (<see cref="Node"/>) в координату (<see cref="Point"/>).
/// Используется при визуализации рёбер графа в Avalonia.
/// </summary>
public class NodeToPointConverter : IValueConverter
{
    /// <summary>
    /// Экземпляр по умолчанию (singleton).
    /// </summary>
    public static readonly NodeToPointConverter Instance = new();

    /// <summary>
    /// Преобразует <see cref="Node"/> в <see cref="Point"/>.
    /// </summary>
    /// <param name="value">Объект типа <see cref="Node"/>.</param>
    /// <param name="targetType">Целевой тип (ожидается <see cref="Point"/>).</param>
    /// <param name="parameter">Не используется.</param>
    /// <param name="culture">Не используется.</param>
    /// <returns>
    /// Объект <see cref="Point"/> с координатами узла.
    /// Смещение <c>+10</c> применяется, чтобы линии рёбер начинались от центра кружка.
    /// </returns>
    public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
    {
        if (value is Node node)
            return new Point(node.X + 10, node.Y + 10); // +10 чтобы линия шла от центра кружка
        return new Point(0, 0);
    }

    /// <summary>
    /// Обратное преобразование не поддерживается.
    /// </summary>
    /// <param name="value">Значение для конвертации.</param>
    /// <param name="targetType">Целевой тип.</param>
    /// <param name="parameter">Не используется.</param>
    /// <param name="culture">Не используется.</param>
    /// <exception cref="NotImplementedException">Всегда выбрасывается.</exception>
    public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        => throw new NotImplementedException();
}
