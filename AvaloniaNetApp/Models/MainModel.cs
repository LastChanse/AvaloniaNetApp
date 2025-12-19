using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Модели приложения.
/// </summary>
namespace AvaloniaNetApp.Models
{
    /// <summary>
    /// Представляет доступный вариант пропускной способности канала связи с указанием стоимости.
    /// Используется для выбора характеристик ребра при проектировании сети.
    /// </summary>
    /// <example>
    /// <code>
    /// var option = new ChannelOption { CapacityBps = 16, Cost = 5 };
    /// Console.WriteLine(option); // Вывод: "16 Байт/с (стоимость: 55)"
    /// </code>
    /// </example>
    public class ChannelOption
    {
        /// <summary>
        /// Пропускная способность канала в байтах в секунду (Байт/с).
        /// </summary>
        public int CapacityBps { get; set; }
        /// <summary>
        /// Стоимость прокладки или использования канала с данной пропускной способностью (в условных денежных единицах).
        /// </summary>
        public double Cost { get; set; }           // Стоимость (условные единицы)
        /// <summary>
        /// Возвращает строковое представление варианта канала для отображения в UI.
        /// </summary>
        /// <returns>Строка вида "Capacity Байт/с (стоимость: Cost)"</returns>
        public override string ToString() => $"{CapacityBps} Байт/с (стоимость: {Cost})";
    }
    
    /// <summary>
    /// Модель узла графа сети. Хранит координаты для визуализации, идентификатор и состояние выделения.
    /// Наследуется от <see cref="ReactiveObject"/> для поддержки реактивных уведомлений об изменениях (INotifyPropertyChanged).
    /// </summary>
    /// <example>
    /// <code>
    /// var node = new Node { Id = 1, X = 100, Y = 200, Weight = 10 };
    /// node.IsSelected = true; // Триггерит обновление UI
    /// Console.WriteLine(node.NameFlow); // Вывод: "У1"
    /// </code>
    /// </example>
    public class Node : ReactiveObject
    {
        private bool _isSelected;

        /// <summary>
        /// Признак того, выделен ли узел в данный момент (например, кликом мыши).
        /// Используется для визуального выделения в интерфейсе.
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set => this.RaiseAndSetIfChanged(ref _isSelected, value);
        }

        /// <summary>
        /// Отображаемое имя узла в формате "У{Id}".
        /// В будущем может быть расширено для показа потока через узел.
        /// </summary>
        /// <example>Для узла с Id = 3 вернёт "У3"</example>
        public string NameFlow => $"У{Id}";

        /// <summary>
        /// Уникальный идентификатор узла в графе. Нумерация обычно начинается с 1.
        /// </summary>
        public int Id { get; set; }

        private double _x;

        /// <summary>
        /// Координата X узла на холсте (в пикселях или условных единицах).
        /// Изменение вызывает реактивное обновление положения в UI.
        /// </summary>
        public double X
        {
            get => _x;
            set => this.RaiseAndSetIfChanged(ref _x, value);
        }

        private double _y;

        /// <summary>
        /// Координата Y узла на холсте.
        /// Изменение вызывает реактивное обновление положения в UI.
        /// </summary>
        public double Y
        {
            get => _y;
            set => this.RaiseAndSetIfChanged(ref _y, value);
        }

        /// <summary>
        /// Вес узла. Может использоваться для представления спроса/предложения трафика, приоритета или задержки.
        /// По умолчанию равен 1.
        /// </summary>
        public double Weight { get; set; } = 1;
    }

    /// <summary>
    /// Модель ориентированного ребра графа (канала связи между двумя узлами).
    /// Хранит текущий поток, пропускную способность, стоимость и задержку.
    /// Поддерживает реактивные уведомления для динамического обновления UI.
    /// </summary>
    /// <example>
    /// <code>
    /// var from = new Node { Id = 1, X = 0, Y = 0 };
    /// var to = new Node { Id = 2, X = 100, Y = 100 };
    /// var edge = new Edge(from, to) { Capacity = 100, Flow = 45.5 };
    /// Console.WriteLine(edge.Label); // "1→2 (f=45.5)"
    /// Console.WriteLine(edge.Cost);  // Стоимость = CapacityCost * Length
    /// </code>
    /// </example>
    public class Edge : ReactiveObject
    {
        /// <summary>
        /// Узел-источник (откуда выходит ребро).
        /// </summary>
        public Node From { get; set; } = null!;

        /// <summary>
        /// Узел-приёмник (куда входит ребро).
        /// </summary>
        public Node To { get; set; } = null!;

        /// <summary>
        /// Создаёт пустое ребро. Требуется для сериализации или создания через рефлексию.
        /// </summary>
        public Edge() { }

        /// <summary>
        /// Создаёт ребро между двумя узлами.
        /// </summary>
        /// <param name="from">Начальный узел</param>
        /// <param name="to">Конечный узел</param>
        public Edge(Node from, Node to)
        {
            From = from;
            To = to;
        }

        private double _flow = 0;

        /// <summary>
        /// Текущий поток данных по ребру (в условных единицах или Байт/с).
        /// Изменение вызывает обновление подписи и визуализации.
        /// </summary>
        public double Flow
        {
            get => _flow;
            set => this.RaiseAndSetIfChanged(ref _flow, value);
        }

        /// <summary>
        /// Длина ребра, вычисляемая по координатам начального и конечного узлов.
        /// Минимальное значение — 1, чтобы избежать деления на ноль в расчётах.
        /// Автоматически обновляется при перемещении узлов.
        /// </summary>
        /// <remarks>
        /// Используется евклидово расстояние: √((To.X - From.X)² + (To.Y - From.Y)²)
        /// </remarks>
        public double Length
        {
            get
            {
                double dx = To.X - From.X;
                double dy = To.Y - From.Y;
                double len = Math.Sqrt(dx * dx + dy * dy);
                return len < 1 ? 1 : len;
            }
        }

        private double _capacity = 1;

        /// <summary>
        /// Максимальная пропускная способность ребра (в тех же единицах, что и поток).
        /// </summary>
        public double Capacity
        {
            get => _capacity;
            set => this.RaiseAndSetIfChanged(ref _capacity, value);
        }

        private double _capacity_cost = 0;

        /// <summary>
        /// Стоимость за единицу пропускной способности на единицу длины (условные единицы).
        /// </summary>
        public double CapacityCost
        {
            get => _capacity_cost;
            set => this.RaiseAndSetIfChanged(ref _capacity_cost, value);
        }

        /// <summary>
        /// Общая стоимость прокладки данного ребра.
        /// Вычисляется как <c>CapacityCost × Length</c>.
        /// </summary>
        /// <remarks>
        /// Позволяет моделировать задачи оптимизации стоимости сети.
        /// </remarks>
        public double Cost => CapacityCost * Length;

        private double _t = 0;

        /// <summary>
        /// Задержка передачи данных по ребру (в миллисекундах или условных единицах времени).
        /// Может использоваться в алгоритмах поиска минимальной задержки.
        /// </summary>
        public double T
        {
            get => _t;
            set => this.RaiseAndSetIfChanged(ref _t, value);
        }

        /// <summary>
        /// Подпись ребра для отображения в интерфейсе.
        /// Формат: "From→To (f=Flow)".
        /// </summary>
        /// <example>Для ребра 1→4 с потоком 30 вернёт "1→4 (f=30)"</example>
        public string Label => $"{From.Id}→{To.Id} (f={Flow})";
    }

    /// <summary>
    /// Основная модель графа сети. Содержит коллекции узлов и рёбер, а также вспомогательные структуры для хранения потоков.
    /// Используется как центральный источник данных в MVVM-архитектуре.
    /// </summary>
    /// <example>
    /// <code>
    /// var graph = new GraphModel();
    /// graph.AddNodes(new[] { new Node { Id = 1, X = 0, Y = 0 }, new Node { Id = 2, X = 100, Y = 100 } });
    /// graph.AddEdges(new[] { new Edge(graph.Nodes[0], graph.Nodes[1]) { Capacity = 50 } });
    /// </code>
    /// </example>
    public class GraphModel
    {
        /// <summary>
        /// Коллекция всех узлов графа. Поддерживает уведомления об изменениях (ObservableCollection).
        /// </summary>
        public ObservableCollection<Node> Nodes { get; set; } = new();

        /// <summary>
        /// Коллекция всех рёбер графа. Поддерживает уведомления об изменениях.
        /// </summary>
        public ObservableCollection<Edge> Edges { get; set; } = new();

        /// <summary>
        /// Словарь для хранения текущих потоков на рёбрах.
        /// Полезен при реализации алгоритмов максимального потока (Форда-Фалкерсона, Эдмондса-Карпа и т.д.).
        /// </summary>
        /// <remarks>
        /// Альтернативно поток можно читать/записывать напрямую через свойство <see cref="Edge.Flow"/>.
        /// Этот словарь может использоваться для быстрых расчётов без привязки к UI.
        /// </remarks>
        public Dictionary<Edge, double> EdgeFlows { get; set; } = new();

        /// <summary>
        /// Добавляет несколько узлов в граф.
        /// </summary>
        /// <param name="nodes">Коллекция узлов для добавления</param>
        public void AddNodes(IEnumerable<Node> nodes)
        {
            foreach (var node in nodes)
                Nodes.Add(node);
        }

        /// <summary>
        /// Добавляет несколько рёбер в граф.
        /// </summary>
        /// <param name="edges">Коллекция рёбер для добавления</param>
        public void AddEdges(IEnumerable<Edge> edges)
        {
            foreach (var edge in edges)
                Edges.Add(edge);
        }
    }
}