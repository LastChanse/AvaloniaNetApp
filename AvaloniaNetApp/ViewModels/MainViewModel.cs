using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using AvaloniaNetApp.Models;
using AvaloniaNetApp.Views;
using GalaSoft.MvvmLight.Command;
using LiveChartsCore;
using LiveChartsCore.Measure;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using ReactiveUI;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reactive;
using System.Windows.Input;

namespace AvaloniaNetApp.ViewModels;

/// <summary>
/// Модель представления главной страницы.
/// Управляет узлами, рёбрами, топологиями и вычислением потоков в графе.
/// </summary>
public class MainViewModel : ViewModelBase
{
    public IEnumerable<ISeries> Series { get; set; }

    /// <summary>
    /// Количество узлов в графе.
    /// </summary>
    private int _nodeCount;

    /// <summary>
    /// Размер пакета для передачи.
    /// </summary>
    private int _packetSize;

    /// <summary>
    /// Выбранный канал связи.
    /// </summary>
    private int _selectedChannel;

    /// <summary>
    /// Модель графа, содержащая узлы, рёбра и потоки.
    /// </summary>
    public GraphModel Graph { get; } = new();

    /// <summary>
    /// Команда открытия и редактирования матрицы нагрузки (load.csv).
    /// </summary>
    public ICommand EditLoadMatrixCommand { get; }

    /// <summary>
    /// Команда открытия и редактирования файла с узлами (nodes.csv).
    /// </summary>
    public ICommand EditNodesMatrixCommand { get; }

    /// <summary>
    /// Команда открытия и редактирования матрицы путей (paths.csv).
    /// </summary>
    public ICommand EditPathsMatrixCommand { get; }


    public ICommand AddNodeCommand { get; }
    public ICommand RemoveNodeCommand { get; }
    public ICommand GenerateGraphCommand { get; }

    
    private async void CreateGraph()
    {
        Graph.Nodes.Clear();
        Graph.Edges.Clear();

        // Создаем нужное число узлов
        for (int i = 0; i < NodeCount; i++)
        {
            Node node = new Node
            {
                Id = i,
                // Можно автогенерировать координаты
                X = 100 * Math.Cos(2 * Math.PI * i / NodeCount) +200,
                Y = 100 * Math.Sin(2 * Math.PI * i / NodeCount) +200
            };

            Graph.Nodes.Add(node);
        }
        
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        string pathEdges = Path.Combine(dataDir, "paths.csv");

        SaveEdgesToFile(Graph.Edges, pathEdges);
        string pathNodes = Path.Combine(dataDir, "nodes.csv");
        SaveNodesToFile(Graph.Nodes, pathNodes);
        GenerateGraph();
    }
    
    // private async void OpenWindowGenerateGraph()
    // {
    //     // var window = new GenerateGraphWindow();
    //     // await window.ShowDialog(GetMainWindow());
    // }

    // вспомогательный метод, чтобы найти главное окно
    // private static Window? GetMainWindow()
    // {
    //     return (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
    // }


    /// <summary>
    /// Количество узлов указанное в графическом поле ввода.
    /// </summary>
    public int NodeCount
    {
        get => _nodeCount;
        set => this.RaiseAndSetIfChanged(ref _nodeCount, value);
    }

    /// <summary>
    /// Размер пакета указанное в графическом поле ввода.
    /// </summary>
    public int PacketSize
    {
        get => _packetSize;
        set => this.RaiseAndSetIfChanged(ref _packetSize, value);
    }

    /// <summary>
    /// Доступные варианты каналов связи.
    /// </summary>
    public ObservableCollection<int> ChannelOptions { get; } =
        new() { 16, 32, 64, 128, 256 };

    /// <summary>
    /// Выбранный канал связи.
    /// </summary>
    public int SelectedChannel
    {
        get => _selectedChannel;
        set => this.RaiseAndSetIfChanged(ref _selectedChannel, value);
    }

    /// <summary>
    /// Топология графа. (по умолчанию Полносвязная)
    /// </summary>
    private string selectedTopology = "Полносвязная";


    /// <summary>
    /// Выбранная топология графа в графическом поле выбора.
    /// </summary>
    public string SelectedTopology
    {
        get => selectedTopology;
        set => this.RaiseAndSetIfChanged(ref selectedTopology, value);
    }

    /// <summary>
    /// Доступные топологии графа.
    /// </summary>
    public ObservableCollection<string> TopologyOptions { get; } = new()
    {
        "Полносвязная",
        "Звезда",
        "Кольцо"
    };

    /// <summary>
    /// Команда генерации графа по выбранной топологии.
    /// </summary>
    public ICommand CreateGraphCommand { get; }


    /// <summary>
    /// Команда обновления графа из файлов данных.
    /// </summary>
    public ICommand UpdateGraphCommand { get; }

    public ICommand SelectNodeCommand { get; }

    public ReactiveCommand<Unit, ViewModelBase> ShowMainViewCommand { get; }
    public ReactiveCommand<Unit, ViewModelBase> ShowGenerateGraphViewCommand { get; }

    public MainViewModel()
    {
        // команды возвращают ViewModel
        //ShowMainViewCommand = ReactiveCommand.Create(() => new MainViewModel());
        //ShowGenerateGraphViewCommand = ReactiveCommand.Create(() => new GenerateGraphViewModel());

        // подписка на результат — чтобы обновлять CurrentView
        //ShowMainViewCommand.Subscribe(vm => CurrentView = vm);
        //ShowGenerateGraphViewCommand.Subscribe(vm => CurrentView = vm);

        // стартовое окно
        //CurrentView = new MainViewModel();
        //ShowMainViewCommand.Subscribe(vm => CurrentView = vm);
        //ShowGenerateGraphViewCommand.Subscribe(vm => CurrentView = vm);
        GenerateGraphCommand = ReactiveCommand.Create(GenerateGraph);
        CreateGraphCommand = ReactiveCommand.Create(CreateGraph);
        UpdateGraphCommand = new GalaSoft.MvvmLight.Command.RelayCommand(UpdateGraphAction);
        EditLoadMatrixCommand = ReactiveCommand.Create(() => OpenExcel("load.csv"));
        EditNodesMatrixCommand = ReactiveCommand.Create(() => OpenExcel("nodes.csv"));
        EditPathsMatrixCommand = ReactiveCommand.Create(() => OpenExcel("paths.csv"));
        AddNodeCommand = ReactiveCommand.Create<double[]>(coords =>
        {
            if (coords.Length != 2) return;
            var node = new Node
            {
                Id = Graph.Nodes.Count > 0 ? Graph.Nodes.Max(n => n.Id) + 1 : 1,
                X = coords[0],
                Y = coords[1],
                Weight = 1
            };
            Graph.Nodes.Add(node);
            string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
            string pathNodes = Path.Combine(dataDir, "nodes.csv");
            SaveNodesToFile(Graph.Nodes, pathNodes);
        });

        RemoveNodeCommand = ReactiveCommand.Create<Node>(node =>
        {
            Graph.Nodes.Remove(node);
            // Можно удалить все рёбра с этим узлом
            var edgesToRemove = Graph.Edges.Where(e => e.From == node || e.To == node).ToList();
            foreach (var e in edgesToRemove)
                Graph.Edges.Remove(e);

            string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
            Directory.CreateDirectory(dataDir);
            string pathEdges = Path.Combine(dataDir, "paths.csv");

            SaveEdgesToFile(Graph.Edges, pathEdges);
            string pathNodes = Path.Combine(dataDir, "nodes.csv");
            SaveNodesToFile(Graph.Nodes, pathNodes);
        });
        SelectNodeCommand = ReactiveCommand.Create<Node>(node =>
        {
            SelectedNode = node;
        });


        Series = new ISeries[]
        {
            new LineSeries<double> { Values = new double[] { 1, 3, 2, 5, 4 } },
            new LineSeries<double> { Values = new double[] { 2, 4, 1, 3, 5 } }
        };
        UpdateGraph();
    }

    private void UpdateGraphAction()
    {
        UpdateGraph();
    }

    /// <summary>
    /// Открывает указанный CSV-файл в Excel (или другой ассоциированной программе).
    /// При отсутствии файла создаётся шаблон.
    /// </summary>
    /// <param name="fileName">Имя файла (например, load.csv).</param>
    private void OpenExcel(string fileName)
    {
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);

        string filePath = Path.Combine(dataDir, fileName);

        if (!File.Exists(filePath))
        {
            CreateTemplate(fileName, filePath);
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = filePath,
                UseShellExecute = true // важно для открытия ассоциированной программой
            });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка открытия файла: {ex.Message}");
        }
    }

    /// <summary>
    /// Создаёт шаблонный CSV-файл для указанного типа матрицы\таблицы.
    /// </summary>
    /// <param name="type">Тип (load/nodes/paths).</param>
    /// <param name="path">Путь к создаваемому файлу.</param>
    private void CreateTemplate(string type, string path)
    {
        var lines = new List<string>();

        if (Graph.Nodes.Count == 0)
        {
            if (type.Contains("load"))
            {
                lines.Add(" ;1;2;3;4");
                lines.Add("1;0;1;2;3");
                lines.Add("2;1;0;4;5");
                lines.Add("3;2;4;0;6");
                lines.Add("4;3;5;6;0");
            }
            else if (type.Contains("nodes"))
            {
                lines.Add("Номер;X;Y;Вес");
                lines.Add("1;100;100;1");
                lines.Add("2;200;200;1");
                lines.Add("3;100;200;1");
                lines.Add("4;400;100;1");
            }
            else if (type.Contains("paths"))
            {
                lines.Add(" ;1;2;3;4");
                lines.Add("1;0;2;2;2");
                lines.Add("2;1;0;0;0");
                lines.Add("3;1;0;0;0");
                lines.Add("4;1;0;0;0");
            }
            File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);
        }
        else
            {
                if (type.Contains("nodes"))
                {
                    SaveNodesToFile(Graph.Nodes, path);
                }
                else if (type.Contains("paths"))
                {
                    SaveEdgesToFile(Graph.Edges, path);
                }
            }
    }

    /// <summary>
    /// Загружает список узлов из CSV-файла.
    /// </summary>
    /// <param name="path">Путь к файлу nodes.csv.</param>
    /// <returns>Список узлов.</returns>
    private List<Node> LoadNodesFromFile(string path)
    {
        var nodes = new List<Node>();

        if (!File.Exists(path))
            return nodes;

        var lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);

        // пропускаем заголовок
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split(';');
            if (parts.Length < 4)
                continue;

            if (int.TryParse(parts[0], out int id) &&
                double.TryParse(parts[1], out double x) &&
                double.TryParse(parts[2], out double y) &&
                double.TryParse(parts[3], out double weight))
            {
                nodes.Add(new Node
                {
                    Id = id,
                    X = x,
                    Y = y,
                    Weight = weight
                });
            }
        }

        return nodes;
    }

    /// <summary>
    /// Загружает матрицу нагрузки NxN из CSV.
    /// </summary>
    /// <param name="path">Путь к файлу load.csv.</param>
    /// <param name="nodeCount">Количество узлов.</param>
    /// <returns>Матрица нагрузок.</returns>
    private double[,] LoadMatrixFromFile(string path, int nodeCount)
    {
        var lines = File.ReadAllLines(path);
        var matrix = new double[nodeCount, nodeCount]; // уже заполнено 0

        if (lines.Length <= 1)
            return matrix; // пустой файл → нулевая матрица

        int rowCount = Math.Min(nodeCount, lines.Length - 1); // строки в файле или NodeCount

        for (int i = 0; i < rowCount; i++)
        {
            var parts = lines[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries);

            // Первый столбец = ID, пропускаем его
            int colCount = Math.Min(nodeCount, parts.Length - 1);

            for (int j = 0; j < colCount; j++)
            {
                if (double.TryParse(parts[j + 1], out double val))
                    matrix[i, j] = val;
                // иначе оставляем 0
            }
            // если колонок меньше nodeCount → оставшиеся уже 0
        }

        // если строк меньше NodeCount → оставшиеся строки уже 0
        return matrix;
    }

    /// <summary>
    /// Загружает матрицу маршрутов NxN из CSV.
    /// </summary>
    /// <param name="path">Путь к файлу paths.csv.</param>
    /// <param name="nodeCount">Количество узлов.</param>
    /// <returns>Матрица маршрутов (int[,] с индексами следующего узла на пути).</returns>
    private int[,] LoadPathsFromFile(string path, int nodeCount)
    {
        var lines = File.ReadAllLines(path);
        var paths = new int[nodeCount, nodeCount];

        for (int i = 1; i <= nodeCount; i++) // пропускаем заголовок
        {
            var parts = lines[i].Split(';', StringSplitOptions.RemoveEmptyEntries);
            for (int j = 1; j <= nodeCount; j++)
            {
                paths[i - 1, j - 1] = int.TryParse(parts[j], out var val) ? val : i; // если не число — оставляем себя
            }
        }

        return paths;
    }

    /// <summary>
    /// Обновляет граф по данным из CSV-файлов (узлы, рёбра, нагрузки).
    /// Пересчитывает потоки.
    /// </summary>
    /// <remarks>
    /// - Загружает узлы из <c>nodes.csv</c>.  
    /// - Загружает рёбра из <c>paths.csv</c>.  
    /// - Загружает матрицу нагрузок из <c>load.csv</c>.  
    /// - После загрузки вызывает <see cref="ComputeFlows"/> для перерасчёта потоков.  
    /// Если хотя бы один файл отсутствует — выводится сообщение в консоль, загрузка прерывается.
    /// </remarks>
    private void UpdateGraph()
    {
        Graph.Nodes.Clear();
        Graph.Edges.Clear();

        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        string nodesFilePath = Path.Combine(dataDir, "nodes.csv");
        string pathsFilePath = Path.Combine(dataDir, "paths.csv");
        string loadFilePath = Path.Combine(dataDir, "load.csv");

        if (!File.Exists(nodesFilePath))
        {
            Console.WriteLine("Файл nodes.csv не найден");
            return;
        }

        // Загружаем узлы
        Graph.AddNodes(LoadNodesFromFile(nodesFilePath));

        if (!File.Exists(pathsFilePath))
        {
            Console.WriteLine("Файл paths.csv не найден");
            return;
        }

        // Загружаем рёбра
        Graph.AddEdges(LoadEdgesFromFile(pathsFilePath, Graph.Nodes));

        if (!File.Exists(loadFilePath))
        {
            Console.WriteLine("Файл load.csv не найден");
            return;
        }

        // Загружаем матрицу нагрузки
        var loadMatrix = LoadMatrixFromFile(loadFilePath, Graph.Nodes.Count);

        NodeCount = Graph.Nodes.Count;
        // Вычисляем потоки
        ComputeFlows(Graph, loadMatrix, LoadPathsFromFile(pathsFilePath, Graph.Nodes.Count));

    }

    /// <summary>
    /// Вычисляет потоки в графе на основе матрицы нагрузок и маршрутов.
    /// </summary>
    /// <param name="graph">Модель графа.</param>
    /// <param name="loadMatrix">Матрица нагрузок.</param>
    /// <param name="pathsMatrix">Матрица маршрутов.</param>
    /// <remarks>
    /// Алгоритм работы:  
    /// 1. Обнуляет текущие потоки на рёбрах.  
    /// 2. Для каждой пары узлов (i, j):  
    ///    - Использует <c>pathsMatrix</c> для пошагового перемещения от i к j.  
    ///    - Увеличивает поток на соответствующих рёбрах на величину <c>loadMatrix[i,j]</c>.  
    /// В итоге каждое ребро содержит суммарный поток через него.  
    /// </remarks>
    private void ComputeFlows(GraphModel graph, double[,] loadMatrix, int[,] pathsMatrix)
    {
        int N = graph.Nodes.Count;

        // Обнуляем потоки рёбер
        foreach (var edge in graph.Edges)
            edge.Flow = 0;
        // Проходим по всем парам узлов
        for (int i = 0; i < N; i++)
        {
            for (int j = 0; j < N; j++)
            {
                if (i == j) continue;

                int current = i;
                while (current > j)
                {
                    int next = pathsMatrix[current, j] - 1; // если 1-индексная матрица

                    // проверка корректности индекса
                    if (next < 0 || next >= N)
                        break; // некорректный путь

                    var edge = graph.Edges.FirstOrDefault(e =>
                        (e.From.Id == graph.Nodes[current].Id && e.To.Id == graph.Nodes[next].Id) ||
                        (e.From.Id == graph.Nodes[next].Id && e.To.Id == graph.Nodes[current].Id)
                    );

                    if (edge != null)
                    {
                        edge.Flow += loadMatrix[i, j];
                    }
                    current = next;
                }
            }
        }
    }


    /// <summary>
    /// Генерирует рёбра графа по выбранной топологии (полносвязная, звезда, кольцо).
    /// Сохраняет результат в paths.csv.
    /// </summary>
    /// <remarks>
    /// - <b>Полносвязная</b>: создаются рёбра между каждой парой узлов.  
    /// - <b>Звезда</b>: вычисляется геометрический центр всех узлов, затем выбирается ближайший к центру узел — он становится центральным. Все остальные соединяются с ним.  
    /// - <b>Кольцо</b>: вычисляется центр всех узлов, узлы сортируются по углу относительно центра (через <c>Math.Atan2</c>), и соединяются последовательно в кольцо.  
    /// После генерации результат сохраняется в <c>paths.csv</c>, затем вызывается <see cref="UpdateGraph"/> для обновления модели.
    /// </remarks>
    private void GenerateGraph()
    {
        Console.WriteLine(">>> Команда GenerateGraphCommand вызвана");
        Graph.Edges.Clear();

        //if (Graph.Nodes.Count == 0) return;

        switch (SelectedTopology)
        {
            case "Полносвязная":
                for (int i = 0; i < Graph.Nodes.Count; i++)
                    for (int j = i + 1; j < Graph.Nodes.Count; j++)
                    {
                        Graph.Edges.Add(new Edge { From = Graph.Nodes[i], To = Graph.Nodes[j] });
                    }
                break;

            case "Звезда":
                // вычисляем центр всех узлов
                double centerX = Graph.Nodes.Average(n => n.X);
                double centerY = Graph.Nodes.Average(n => n.Y);

                // находим узел, ближайший к центру
                Node centerNode = Graph.Nodes
                    .OrderBy(n => Math.Pow(n.X - centerX, 2) + Math.Pow(n.Y - centerY, 2))
                    .First();

                foreach (var node in Graph.Nodes)
                {
                    if (node != centerNode)
                        Graph.Edges.Add(new Edge { From = centerNode, To = node });
                }
                break;

            case "Кольцо":
                // центр графа
                double cx = Graph.Nodes.Average(n => n.X);
                double cy = Graph.Nodes.Average(n => n.Y);

                // сортируем узлы по углу относительно центра
                var sortedNodes = Graph.Nodes
                    .OrderBy(n => Math.Atan2(n.Y - cy, n.X - cx))
                    .ToList();

                for (int i = 0; i < sortedNodes.Count; i++)
                {
                    Graph.Edges.Add(new Edge
                    {
                        From = sortedNodes[i],
                        To = sortedNodes[(i + 1) % sortedNodes.Count]
                    });
                }
                break;
        }

        // Сохраняем сгенерированные рёбра в CSV
        SaveEdgesToFile(Graph.Edges, Path.Combine(AppContext.BaseDirectory, "Data", "paths.csv"));
        UpdateGraph();
    }

    /// <summary>
    /// Загружает рёбра графа из CSV-файла.
    /// </summary>
    /// <param name="path">Путь к файлу paths.csv.</param>
    /// <param name="nodes">Список узлов.</param>
    /// <returns>Список рёбер.</returns>
    /// <remarks>
    /// Формат CSV:  
    /// - Первая строка — заголовок с номерами узлов.  
    /// - Каждая последующая строка:  
    ///   - Первый элемент — ID исходного узла.  
    ///   - Остальные элементы — ID целевых узлов или "0", если ребра нет.  
    /// </remarks>
    private List<Edge> LoadEdgesFromFile(string path, ObservableCollection<Node> nodes)
    {
        var edges = new List<Edge>();
        var lines = File.ReadAllLines(path);
        
        if (lines.Length <= 1)
            return edges;

        // Заголовок; читается, но не используется
        // partsHeader = lines[0].Split(';')

        for (int i = 1; i < lines.Length; i++)
        {
            var parts = lines[i].Split(';', StringSplitOptions.RemoveEmptyEntries);

            // parts[0] = fromId
            if (!int.TryParse(parts[0], out int fromId))
                continue;

            var fromNode = nodes.FirstOrDefault(n => n.Id == fromId);
            if (fromNode == null)
                continue;

            // Перебираем все столбцы, начиная со второго
            for (int j = 1; j < parts.Length; j++)
            {
                if (!int.TryParse(parts[j], out int toId))
                    continue;

                // 0 = нет ребра
                if (toId == 0)
                    continue;

                var toNode = nodes.FirstOrDefault(n => n.Id == toId);
                if (toNode == null)
                    continue;

                edges.Add(new Edge
                {
                    From = fromNode,
                    To = toNode
                });
            }
        }

        return edges;
    }

    /// <summary>
    /// Сохраняет рёбра графа в CSV-файл.
    /// </summary>
    /// <param name="edges">Коллекция рёбер.</param>
    /// <param name="path">Путь к файлу.</param>
    /// <remarks>
    /// Формат CSV:  
    /// - Первая строка: заголовок с номерами всех узлов.  
    /// - Каждая последующая строка описывает исходящий узел:  
    ///   - Первый элемент — его ID.  
    ///   - Остальные элементы: номер целевого узла, если ребро существует; "0", если рёбра нет.  
    /// Таким образом получается матрица смежности с номерами узлов вместо единиц.
    /// </remarks>
    private void SaveEdgesToFile(IEnumerable<Edge> edges, string path)
    {
        var nodes = Graph.Nodes.Select(n => n).Distinct().OrderBy(n => n.Id).ToList();
        var lines = new List<string>();
        File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);

        // Заголовок
        lines.Add(";" + string.Join(";", nodes.Select(n => n.Id)));

        for (int i = 0; i < nodes.Count; i++)
        {
            var row = new List<string> { nodes[i].Id.ToString() };
            for (int j = 0; j < nodes.Count; j++)
            {
                var exists = edges.Any(e => (e.From == nodes[i] && e.To == nodes[j]) || (e.From == nodes[j] && e.To == nodes[i]));
                row.Add(exists ? nodes[j].Id.ToString() : "0");
            }
            lines.Add(string.Join(";", row));
        }

        File.WriteAllLines(path, lines);
    }

    private void SaveNodesToFile(IEnumerable<Node> nodes, string path)
    {
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);

        var lines = new List<string> { "Номер;X;Y;Вес" };
        lines.AddRange(Graph.Nodes.Select(n => $"{n.Id};{n.X};{n.Y};{n.Weight}"));
        File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);
    }

    public void AddNode(double x, double y)
    {
        var node = new Node { X = x, Y = y };
        Graph.Nodes.Add(node);
    }

    private Node? _selectedNode;
    public Node? SelectedNode
    {
        get => _selectedNode;
        set => this.RaiseAndSetIfChanged(ref _selectedNode, value);
    }

}
