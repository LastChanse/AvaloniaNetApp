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
    /// Модель узла графа.
    /// </summary>
    public class Node : ReactiveObject
    {

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set => this.RaiseAndSetIfChanged(ref _isSelected, value);
        }

        /// <summary>
        /// Поток, проходящий через узел.
        /// </summary>
        //public double Flow { get; set; } = 0;

        /// <summary>
        /// Отображаемое имя узла с указанием потока.
        /// Формат: <c>У{Id} ({Flow})</c>.
        /// </summary>
        public string NameFlow => $"У{Id}";

        /// <summary>
        /// Уникальный идентификатор узла.
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// Координата X для визуализации.
        /// </summary>
        private double _x;
        public double X
        {
            get => _x;
            set => this.RaiseAndSetIfChanged(ref _x, value);
        }

        /// <summary>
        /// Координата Y для визуализации.
        /// </summary>
        private double _y;
        public double Y
        {
            get => _y;
            set => this.RaiseAndSetIfChanged(ref _y, value);
        }

        /// <summary>
        /// Вес узла (например, поток или задержка).
        /// </summary>
        public double Weight { get; set; } = 1;
    }

    /// <summary>
    /// Модель ребра графа (связь между двумя узлами)
    /// </summary>
    public class Edge : ReactiveObject
    {
        /// <summary>
        /// Начальный узел.
        /// </summary>
        public Node From { get; set; } = null!;

        /// <summary>
        /// Конечный узел.
        /// </summary>
        public Node To { get; set; } = null!;

        private double _flow;

        private Node linkingNode;
        private Node node;
        public Edge() { }
        public Edge(Node from, Node to)
        {
            From = from;
            To = to;
        }

        /// <summary>
        /// Текущий поток по ребру.
        /// </summary>
        public double Flow
        {
            get => _flow;
            set
            {
                this.RaiseAndSetIfChanged(ref _flow, value);
            }
        }


        /// <summary>
        /// Подпись для UI.
        /// </summary>
        public string Label => $"{From.Id}→{To.Id} (f={Flow})";
    }

    /// <summary>
    /// Модель графа, содержащая узлы, рёбра и потоки.
    /// </summary>
    public class GraphModel
    {
        /// <summary>
        /// Коллекция узлов графа.
        /// </summary>
        public ObservableCollection<Node> Nodes { get; set; } = new();

        /// <summary>
        /// Коллекция рёбер графа.
        /// </summary>
        public ObservableCollection<Edge> Edges { get; set; } = new();

        /// <summary>
        /// Словарь потоков на рёбрах.
        /// Ключ: ребро, значение: величина потока.
        /// </summary>
        public Dictionary<Edge, double> EdgeFlows { get; set; } = new();

        /// <summary>
        /// Добавляет узлы в граф.
        /// </summary>
        /// <param name="nodes">Список узлов для добавления.</param>
        public void AddNodes(IEnumerable<Node> nodes)
        {
            foreach (var node in nodes)
                Nodes.Add(node);
        }

        /// <summary>
        /// Добавляет рёбра в граф.
        /// </summary>
        /// <param name="edges">Список рёбер для добавления.</param>
        public void AddEdges(IEnumerable<Edge> edges)
        {
            foreach (var edge in edges)
                Edges.Add(edge);
        }
    }
}