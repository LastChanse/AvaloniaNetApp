using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

namespace AvaloniaNetApp.Converters
{
    /// <summary>
    /// Конвертер, преобразующий булево значение в кисть (Brush) для визуального выделения элементов.
    /// Используется, например, для изменения цвета узла или ребра в зависимости от состояния (выделен/не выделен).
    /// </summary>
    /// <remarks>
    /// По умолчанию:
    /// - true  → Orange (выделено)
    /// - false → LightBlue (обычное состояние)
    /// 
    /// Цвета можно переопределить через свойства <see cref="TrueBrush"/> и <see cref="FalseBrush"/>.
    /// </remarks>
    /// <example>
    /// В XAML:
    /// <code>
    /// <![CDATA[
    /// <Window.Resources>
    ///     <local:BoolToBrushConverter x:Key="BoolToBrush" />
    /// </Window.Resources>
    /// 
    /// <Ellipse Fill="{Binding IsSelected, Converter={StaticResource BoolToBrush}}" />
    /// ]]>
    /// </code>
    /// Узел будет оранжевым при IsSelected = true и светло-голубым в противном случае.
    /// </example>
    public class BoolToBrushConverter : IValueConverter
    {
        /// <summary>
        /// Кисть, используемая при значении <c>true</c> (например, для выделенного состояния).
        /// Значение по умолчанию: <see cref="Brushes.Orange"/>.
        /// </summary>
        public IBrush TrueBrush { get; set; } = Brushes.Orange;

        /// <summary>
        /// Кисть, используемая при значении <c>false</c> (обычное состояние).
        /// Значение по умолчанию: <see cref="Brushes.LightBlue"/>.
        /// </summary>
        public IBrush FalseBrush { get; set; } = Brushes.LightBlue;

        /// <summary>
        /// Преобразует булево значение в соответствующую кисть.
        /// </summary>
        /// <param name="value">Ожидается значение типа <see cref="bool"/>.</param>
        /// <param name="targetType">Тип целевого свойства (обычно <see cref="IBrush"/>).</param>
        /// <param name="parameter">Не используется. Можно передать null.</param>
        /// <param name="culture">Культура (не влияет на результат).</param>
        /// <returns><see cref="TrueBrush"/> если value = true, иначе <see cref="FalseBrush"/>.</returns>
        /// <remarks>
        /// Если value не является bool или null, возвращается <see cref="FalseBrush"/>.
        /// </remarks>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b && b)
                return TrueBrush;

            return FalseBrush;
        }

        /// <summary>
        /// Обратное преобразование (Brush → bool).
        /// </summary>
        /// <param name="value">Кисть, полученная от UI.</param>
        /// <param name="targetType">Ожидается <see cref="bool"/>.</param>
        /// <param name="parameter">Не используется.</param>
        /// <param name="culture">Культура (не влияет).</param>
        /// <returns>true, если переданная кисть совпадает с <see cref="TrueBrush"/>, иначе false.</returns>
        /// <remarks>
        /// Реализация предотвращает возникновение исключений при двухстороннем биндинге.
        /// Сравнение производится по ссылке (ReferenceEquals), что достаточно для стандартных SolidColorBrush.
        /// </remarks>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is IBrush brush)
                return ReferenceEquals(brush, TrueBrush);

            return false;
        }
    }
}