using Avalonia;
using Avalonia.Data.Converters;
using AvaloniaNetApp.Models;
using System;
using System.Globalization;

namespace AvaloniaNetApp.ViewModels;

/// <summary>
/// Конвертер для преобразования узлов (<see cref="Node"/>) ребра (<see cref="Edge"/>) в координаты середины ребра (<see cref="Point"/>).
/// Используется при визуализации рёбер графа в Avalonia.
/// </summary>
public class EdgeToMidPointConverter : IValueConverter
{
    /// <summary>
    /// Экземпляр по умолчанию (singleton).
    /// </summary>
    public static readonly EdgeToMidPointConverter Instance = new();

    /// <summary>
    /// Преобразует координаты узлов <see cref="Node"/> From и To в координаты <see cref="Point"/> центра ребра (<see cref="Edge"/>).
    /// </summary>
    /// <param name="value">Объект типа <see cref="Edge"/>.</param>
    /// <param name="targetType">Целевой тип (ожидается <see cref="Point"/>).</param>
    /// <param name="parameter">Не используется.</param>
    /// <param name="culture">Не используется.</param>
    /// <returns>
    /// Объект <see cref="Point"/> с координатами центра ребра.
    /// (edge.From.X + edge.To.X) / 2.0 центр по X
    /// (edge.From.Y + edge.To.Y) / 2.0 центр по Y
    /// </returns>
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is Edge edge)
        {
            double midX = (edge.From.X + edge.To.X) / 2.0;
            double midY = (edge.From.Y + edge.To.Y) / 2.0;

            if (parameter?.ToString() == "X") return midX;
            if (parameter?.ToString() == "Y") return midY;

            return new Point(midX, midY);
        }

        if (parameter?.ToString() == "X") return 0.0;
        if (parameter?.ToString() == "Y") return 0.0;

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
