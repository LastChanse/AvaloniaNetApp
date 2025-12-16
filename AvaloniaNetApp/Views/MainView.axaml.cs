using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Media;
using AvaloniaNetApp.Models;
using AvaloniaNetApp.ViewModels;
using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

namespace AvaloniaNetApp.Views;

/// <summary>
/// Основное представление для визуализации и редактирования сети.
/// Поддерживает создание, удаление, перемещение узлов, связывание рёбер,
/// панорамирование и масштабирование.
/// </summary>
public partial class MainView : UserControl
{

    /// <summary>
    /// Узел, который в данный момент перетаскивается.
    /// </summary>
    private Node? _draggedNode;

    /// <summary>
    /// Смещение курсора относительно центра узла при начале перетаскивания.
    /// </summary>
    private Point _dragOffset;

    /// <summary>
    /// Узел, выбранный для связывания.
    /// </summary>
    private Node? _linkingNode = null;


    /// <summary>
    /// Текущий масштаб графа.
    /// </summary>
    private double _scale = 1.0;

    /// <summary>
    /// Трансформация масштабирования для холста.
    /// </summary>
    private ScaleTransform _scaleTransform = new ScaleTransform(1, 1);

    /// <summary>
    /// Трансформация смещения (панорамирования) для холста.
    /// </summary>
    private TranslateTransform _translateTransform = new TranslateTransform();

    /// <summary>
    /// Группа трансформаций (масштаб + смещение).
    /// </summary>
    private TransformGroup _transformGroup = new TransformGroup();

    /// <summary>
    /// Последняя точка панорамирования (для отслеживания перемещения холста).
    /// </summary>
    private Point? _lastPanPoint = null;

    /// <summary>
    /// ViewModel графа, связанная с данным представлением.
    /// </summary>
    public MainViewModel ViewModel => (MainViewModel)DataContext!;

    /// <summary>
    /// Конструктор. Инициализирует граф и трансформации.
    /// </summary>
    public MainView()
    {
        InitializeComponent();
        DataContext = new MainViewModel();

        _transformGroup.Children.Add(_scaleTransform);
        _transformGroup.Children.Add(_translateTransform);
        GraphCanvas.RenderTransform = _transformGroup;
        // Пути к файлам
        //string dataDir = System.IO.Path.Combine(AppContext.BaseDirectory, "Data");
        //string pathEdges = System.IO.Path.Combine(dataDir, "paths.csv");
        //string pathNodes = System.IO.Path.Combine(dataDir, "nodes.csv");

        // Подписка на изменения коллекции узлов
        ViewModel.Graph.Nodes.CollectionChanged += (_, __) =>
        {
            DrawGraph();
            //DataContext.SaveNodesToFile(ViewModel.Graph.Nodes, pathNodes);
        };

        // Подписка на изменения коллекции рёбер
        ViewModel.Graph.Edges.CollectionChanged += (_, __) =>
        {
            
            DrawGraph();
            //DataContext.SaveEdgesToFile(ViewModel.Graph.Edges, pathEdges);
        };
        DrawGraph();
    }

    /// <summary>
    /// Перерисовывает граф (узлы и рёбра) на холсте.
    /// </summary>
    private void DrawGraph()
    {
        GraphCanvas.Children.Clear();

        // Рёбра
        foreach (var edge in ViewModel.Graph.Edges)
        {
            var line = new Line
            {
                StartPoint = new Point(edge.From.X, edge.From.Y),
                EndPoint = new Point(edge.To.X, edge.To.Y),
                Stroke = Brushes.Black,
                StrokeThickness = 2
            };
            GraphCanvas.Children.Add(line);
            
            // --- ДОБАВЛЯЕМ ПОКАЗАТЕЛЬ ПОТОКА ---
            // середина линии
            double midX = (edge.From.X + edge.To.X) / 2;
            double midY = (edge.From.Y + edge.To.Y) / 2;

            var flowText = new TextBlock
            {
                Text = edge.Flow.ToString("0.##"),
                Foreground = Brushes.DarkRed,
                Background = Brushes.White,
                FontSize = 14,
                Padding = new Thickness(2)
            };
            
            ToolTip.SetTip(line, $"Поток = {edge.Flow:0.##}");
            Console.WriteLine(edge.From.Id);
            Console.WriteLine(edge.Flow);
            Console.WriteLine("---");
            ToolTip.SetPlacement(line, PlacementMode.Pointer);
            ToolTip.SetVerticalOffset(line, -30);

            GraphCanvas.Children.Add(flowText);
        }
        
        // Узлы
        foreach (var node in ViewModel.Graph.Nodes)
        {
            var ellipse = new Ellipse
            {
                Width = 20,
                Height = 20,
                Fill = Brushes.LightBlue
            };
            Canvas.SetLeft(ellipse, node.X - 10);
            Canvas.SetTop(ellipse, node.Y - 10);

            ellipse.PointerPressed += (s, e) =>
            {
                _draggedNode = node;
                _dragOffset = e.GetPosition(GraphCanvas);
                e.Pointer.Capture(ellipse);
            };

            ellipse.PointerMoved += (s, e) =>
            {
                if (_draggedNode == node && e.GetCurrentPoint(GraphCanvas).Properties.IsLeftButtonPressed)
                {
                    var pos = e.GetPosition(GraphCanvas);
                    node.X += (pos.X - _dragOffset.X) / _scale;
                    node.Y += (pos.Y - _dragOffset.Y) / _scale;
                    _dragOffset = pos;
                    DrawGraph();
                }
            };

            ellipse.PointerReleased += (s, e) =>
            {
                _draggedNode = null;
                e.Pointer.Capture(null);
            };
            GraphCanvas.Children.Add(ellipse);
            
            // --- Добавляем номер узла ---
            var nodeText = new TextBlock
            {
                Text = node.Id.ToString(),
                FontSize = 12,
                Foreground = Brushes.Black,
                FontWeight = Avalonia.Media.FontWeight.Bold,
                Background = Brushes.Transparent
            };

            // Центрируем текст относительно узла
            Canvas.SetLeft(nodeText, node.X - 6); // немного смещаем, чтобы центр был в узле
            Canvas.SetTop(nodeText, node.Y - 8);
            GraphCanvas.Children.Add(nodeText);
        }
    }

    /// <summary>
    /// Обработчик нажатия мыши по холсту графа.
    /// Поддерживает контекстное меню (правый клик), добавление/удаление узлов и связывание рёбер.
    /// </summary>
    private void GraphCanvas_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        var point = e.GetPosition(GraphCanvas);

        if (e.GetCurrentPoint(GraphCanvas).Properties.IsRightButtonPressed)
        {
            var node = ViewModel.Graph.Nodes.FirstOrDefault(n =>
                Math.Abs(n.X * _scale + _translateTransform.X - point.X) < 10 &&
                Math.Abs(n.Y * _scale + _translateTransform.Y - point.Y) < 10);

            var menu = new ContextMenu();
            menu.Items.Clear();

            if (node != null)
            {
                var deleteItem = new MenuItem { Header = "Удалить узел" };
                deleteItem.Click += (_, _) =>
                {
                    for (int i = ViewModel.Graph.Edges.Count - 1; i >= 0; i--)
                    {
                        var edge = ViewModel.Graph.Edges[i];
                        if (edge.From == node || edge.To == node)
                            ViewModel.Graph.Edges.RemoveAt(i);
                    }


                    // Удаляем сам узел
                    ViewModel.Graph.Nodes.Remove(node);

                    // Перерисовываем граф
                    DrawGraph();
                };
                menu.Items.Add(deleteItem);

                var linkItem = new MenuItem { Header = "Связать" };
                linkItem.Click += (_, _) =>
                {
                    _linkingNode = node;
                };
                menu.Items.Add(linkItem);
            }
            else
            {
                var addItem = new MenuItem { Header = "Создать узел" };
                addItem.Click += (_, _) =>
                {
                    ViewModel.AddNode(
                        (point.X - _translateTransform.X) / _scale,
                        (point.Y - _translateTransform.Y) / _scale
                    );
                    DrawGraph();
                };
                menu.Items.Add(addItem);

                // Если правый клик по пустому месту, отменяем связывание
                _linkingNode = null;
            }

            menu.Open(GraphCanvas);
            return;
        }

        if (e.GetCurrentPoint(GraphCanvas).Properties.IsLeftButtonPressed)
        {
            var node = ViewModel.Graph.Nodes.FirstOrDefault(n =>
                Math.Abs(n.X * _scale + _translateTransform.X - point.X) < 10 &&
                Math.Abs(n.Y * _scale + _translateTransform.Y - point.Y) < 10);

            if (node != null)
            {
                if (_linkingNode != null && _linkingNode != node)
                {
                    // Создаём связь от выбранного узла к текущему
                    ViewModel.Graph.Edges.Add(new Edge(_linkingNode, node));
                    DrawGraph();
                }
                else
                {
                    // Перетаскивание узла
                    _draggedNode = node;
                    _dragOffset = point;
                    e.Pointer.Capture(GraphCanvas);
                }
            }
        }
    }

    /// <summary>
    /// Обработчик перемещения мыши.
    /// Реализует перетаскивание узлов и панорамирование графа.
    /// </summary>
    private void GraphCanvas_PointerMoved(object? sender, PointerEventArgs e)
    {
        var point = e.GetPosition(GraphCanvas);

        // Перетаскивание узла
        if (_draggedNode != null && e.GetCurrentPoint(GraphCanvas).Properties.IsLeftButtonPressed)
        {
            _draggedNode.X += (point.X - _dragOffset.X) / _scale;
            _draggedNode.Y += (point.Y - _dragOffset.Y) / _scale;
            _dragOffset = point;
            DrawGraph();
            return;
        }

        // Панорамирование
        if (_lastPanPoint.HasValue)
        {
            _translateTransform.X += point.X - _lastPanPoint.Value.X;
            _translateTransform.Y += point.Y - _lastPanPoint.Value.Y;
            _lastPanPoint = point;
            DrawGraph();
        }
    }
    /// <summary>
    /// Обработчик отпускания кнопки мыши.
    /// Сбрасывает захват узла и завершает панорамирование.
    /// </summary>
    private void GraphCanvas_PointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        _draggedNode = null;
        _lastPanPoint = null;
        e.Pointer.Capture(null); // освобождаем захват мыши
    }

    /// <summary>
    /// Обработчик прокрутки колёсика мыши.
    /// Масштабирует граф (увеличение/уменьшение).
    /// </summary>
    private void GraphCanvas_PointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        var delta = e.Delta.Y > 0 ? 1.1 : 0.9;
        _scale *= delta;
        _scale = Math.Clamp(_scale, 0.2, 5);

        _scaleTransform.ScaleX = _scale;
        _scaleTransform.ScaleY = _scale;

        DrawGraph();
    }

}
