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
    
    /// <summary>
    /// Средняя задержка передачи по сети (в секундах). Вычисляется как среднее значение задержек по всем рёбрам с конечной задержкой.
    /// </summary>
    private double _averageDelay;
    
    /// <summary>
    /// Средняя задержка передачи по сети (в секундах). Вычисляется как среднее значение задержек по всем рёбрам с конечной задержкой.
    /// </summary>
    public double AverageDelay
    {
        get => _averageDelay;
        private set => this.RaiseAndSetIfChanged(ref _averageDelay, value);
    }

    /// <summary>
    /// Общая стоимость прокладки всех каналов сети (сумма CapacityCost по всем рёбрам).
    /// </summary>
    private double _totalCost;
    /// <summary>
    /// Общая стоимость прокладки всех каналов сети (сумма CapacityCost по всем рёбрам).
    /// </summary>
    public double TotalCost
    {
        get => _totalCost;
        private set => this.RaiseAndSetIfChanged(ref _totalCost, value);
    }
    /// <summary>
        /// Коллекция серий данных для отображения графиков (например, в LiveCharts).
        /// В текущей реализации содержит тестовые данные.
        /// </summary>
        /// <remarks>
        /// В будущем может использоваться для визуализации потоков, задержек или стоимости по узлам/времени.
        /// </remarks>
    public IEnumerable<ISeries> Series { get; set; }

    /// <summary>
    /// Количество узлов в графе.
    /// </summary>
    private int _nodeCount;

    /// <summary>
    /// Размер пакета для передачи.
    /// </summary>
    private int _packetSize = 1;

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
    
    /// <summary>
    /// Команда открытия и редактирования таблицы каналов (channels.csv).
    /// </summary>
    public ICommand EditChannelsCommand { get; }


    /// <summary>
    /// Команда открытия и редактирования таблицы рёбер (edges.csv).
    /// </summary>
    public ICommand EditEdgesCommand { get; }

    /// <summary>
    /// Команда добавления нового узла по координатам (вызывается из представления).
    /// </summary>
    public ICommand AddNodeCommand { get; }

    /// <summary>
    /// Команда удаления выбранного узла вместе со всеми связанными рёбрами.
    /// </summary>
    public ICommand RemoveNodeCommand { get; }

    /// <summary>
    /// Команда генерации графа по выбранной топологии (устаревшая, используется GenerateGraphCommand).
    /// </summary>
    public ICommand GenerateGraphCommand { get; }

    /// <summary>
    /// Создаёт новый граф с узлами, расположенными по окружности.
    /// Используется при нажатии кнопки "Создать граф" с указанным количеством узлов.
    /// </summary>
    /// <remarks>
    /// После создания узлов сохраняет их в nodes.csv и вызывает генерацию рёбер по текущей топологии.
    /// </remarks>
    private async void CreateGraph()
    {
        Graph.Nodes.Clear();
        Graph.Edges.Clear();

        // Создаем нужное число узлов с Id начиная с 1
        for (int i = 0; i < NodeCount; i++)
        {
            Node node = new Node
            {
                Id = i + 1,  // ← ИСПРАВЛЕНО: теперь 1,2,3,...
                X = 200 + 100 * Math.Cos(2 * Math.PI * i / NodeCount),
                Y = 200 + 100 * Math.Sin(2 * Math.PI * i / NodeCount)
            };

            Graph.Nodes.Add(node);
        }

        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);

        string pathNodes = Path.Combine(dataDir, "nodes.csv");
        SaveNodesToFile(Graph.Nodes, pathNodes);
        SaveEdgesParametersToFile();

        // Сначала сохраняем узлы, потом генерируем рёбра
        GenerateGraph();
    }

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
        set => this.RaiseAndSetIfChanged(ref _packetSize, value < 1 ? 1 : value);
    }

    /// <summary>
    /// Доступные варианты каналов связи (загружаются из channels.csv)
    /// </summary>
    public ObservableCollection<ChannelOption> ChannelOptions { get; } = new();

    /// <summary>
    /// Выбранный канал связи.
    /// </summary>
    private ChannelOption? _selectedChannel;
    /// <summary>
    /// Выбранный канал связи (объект, а не просто число)
    /// </summary>
    public ChannelOption? SelectedChannel
    {
        get => _selectedChannel;
        set => this.RaiseAndSetIfChanged(ref _selectedChannel, value);
    }

    /// <summary>
    /// Топология графа. (по _selectedChannelумолчанию Полносвязная)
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
    /// <summary>
    /// Команда выбора узла (для выделения и отображения свойств).
    /// </summary>
    public ICommand SelectNodeCommand { get; }

    public MainViewModel()
    {
        GenerateGraphCommand = ReactiveCommand.Create(GenerateGraph);
        CreateGraphCommand = ReactiveCommand.Create(CreateGraph);
        UpdateGraphCommand = new GalaSoft.MvvmLight.Command.RelayCommand(UpdateGraphAction);
        EditLoadMatrixCommand = ReactiveCommand.Create(() => OpenExcel("load.csv"));
        EditNodesMatrixCommand = ReactiveCommand.Create(() => OpenExcel("nodes.csv"));
        EditPathsMatrixCommand = ReactiveCommand.Create(() => OpenExcel("paths.csv"));
        EditChannelsCommand = ReactiveCommand.Create(() => OpenExcel("channels.csv"));
        EditEdgesCommand = ReactiveCommand.Create(() => OpenExcel("edges.csv"));
        AddNodeCommand = ReactiveCommand.Create<double[]>(coords =>
        {
            if (coords.Length != 2) return;

            // Создаём узел с правильным Id
            int newId = Graph.Nodes.Any() ? Graph.Nodes.Max(n => n.Id) + 1 : 1;

            var node = new Node
            {
                Id = newId,
                X = coords[0],
                Y = coords[1],
                Weight = 1
            };

            Graph.Nodes.Add(node);
        });

        RemoveNodeCommand = ReactiveCommand.Create<Node>(node =>
        {
            Graph.Nodes.Remove(node);
            var edgesToRemove = Graph.Edges.Where(e => e.From == node || e.To == node).ToList();
            foreach (var e in edgesToRemove)
                Graph.Edges.Remove(e);

            string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
            Directory.CreateDirectory(dataDir);
            string pathEdges = Path.Combine(dataDir, "paths.csv");

            SaveEdgesToFile(Graph.Edges, pathEdges);
            string pathNodes = Path.Combine(dataDir, "nodes.csv");
            SaveNodesToFile(Graph.Nodes, pathNodes);
            SaveEdgesParametersToFile();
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
        
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        string pathEdges = Path.Combine(dataDir, "paths.csv");
        string pathNodes = Path.Combine(dataDir, "nodes.csv");
        
        // Подписка на изменения координат уже существующих узлов
        foreach (var node in Graph.Nodes)
        {
            node.WhenAnyValue(n => n.X, n => n.Y)
                .Subscribe(_ =>
                {
                    SaveNodesToFile(Graph.Nodes, pathNodes);
                    SaveEdgesToFile(Graph.Edges, pathEdges);
                    SaveEdgesParametersToFile();
                });
        }

        // Подписка на новые узлы (чтобы отслеживать их перемещение)
        Graph.Nodes.CollectionChanged += (s, e) =>
        {
            if (e.NewItems != null)
            {
                foreach (Node node in e.NewItems)
                {
                    node.WhenAnyValue(n => n.X, n => n.Y)
                        .Subscribe(_ => {
                            SaveNodesToFile(Graph.Nodes, pathNodes);
                            SaveEdgesParametersToFile();
                        });
                }
            }
        };
        
        UpdateGraph();
        LoadChannelOptions();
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
        // Если узлов нет — старый шаблон для примера
        if (type.Contains("load"))
        {
            lines.Add(" ;1;2;3;4");
            lines.Add("1;0;0;0;0");
            lines.Add("2;0;0;0;0");
            lines.Add("3;0;0;0;0");
            lines.Add("4;0;0;0;0");
        }
        else if (type.Contains("nodes"))
        {
            lines.Add("Номер;X;Y;Вес");
            lines.Add("1;100;100;1");
            lines.Add("2;300;100;1");
            lines.Add("3;200;250;1");
            lines.Add("4;400;250;1");
        }
        else if (type.Contains("paths"))
        {
            lines.Add(" ;1;2;3;4");
            lines.Add("1;-;-;-;-");
            lines.Add("2;-;-;-;-");
            lines.Add("3;-;-;-;-");
            lines.Add("4;-;-;-;-");
        }
    }
    else
    {
        // Если узлы уже есть — генерируем актуальные шаблоны
        var sortedNodes = Graph.Nodes.OrderBy(n => n.Id).ToList();

        if (type.Contains("nodes"))
        {
            SaveNodesToFile(Graph.Nodes, path);
            return;
        }

        if (type.Contains("load"))
        {
            lines.Add(" ;" + string.Join(";", sortedNodes.Select(n => n.Id)));
            foreach (var from in sortedNodes)
            {
                var row = new List<string> { from.Id.ToString() };
                foreach (var to in sortedNodes)
                {
                    row.Add(from.Id == to.Id ? "0" : "0"); // всё 0
                }
                lines.Add(string.Join(";", row));
            }
        }
        else if (type.Contains("paths"))
        {
            lines.Add(" ;" + string.Join(";", sortedNodes.Select(n => n.Id)));
            foreach (var from in sortedNodes)
            {
                var row = new List<string> { from.Id.ToString() };
                foreach (var to in sortedNodes)
                {
                    row.Add(from.Id == to.Id ? "-" : "-");
                }
                lines.Add(string.Join(";", row));
            }
        }
    }

    File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);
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
        var matrix = new double[nodeCount, nodeCount];

        if (!File.Exists(path)) return matrix;

        var lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);
        if (lines.Length <= 1) return matrix;

        var nodes = Graph.Nodes.OrderBy(n => n.Id).ToList();
        var idToIndex = nodes.Select((n, i) => new { n.Id, i }).ToDictionary(x => x.Id, x => x.i);

        // Читаем заголовок для столбцов
        var headerParts = lines[0].Split(';', StringSplitOptions.RemoveEmptyEntries);
        var columnIds = new List<int>();
        for (int i = 1; i < headerParts.Length; i++)
        {
            if (int.TryParse(headerParts[i], out int colId))
                columnIds.Add(colId);
        }

        for (int lineIdx = 1; lineIdx < lines.Length; lineIdx++)
        {
            var parts = lines[lineIdx].Split(';', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;

            if (!int.TryParse(parts[0], out int rowId)) continue;
            if (!idToIndex.TryGetValue(rowId, out int rowIdx)) continue;

            for (int col = 0; col < columnIds.Count && col + 1 < parts.Length; col++)
            {
                int colId = columnIds[col];
                if (!idToIndex.TryGetValue(colId, out int colIdx)) continue;

                if (double.TryParse(parts[col + 1], out double val))
                {
                    matrix[rowIdx, colIdx] = val;
                }
            }
        }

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
        var paths = new int[nodeCount, nodeCount];

        if (!File.Exists(path)) return paths;

        var lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);
        if (lines.Length <= 1) return paths;

        var nodes = Graph.Nodes.OrderBy(n => n.Id).ToList();

        for (int i = 0; i < nodeCount && i + 1 < lines.Length; i++)
        {
            var parts = lines[i + 1].Split(';');
            if (parts.Length < nodeCount + 1) continue;

            for (int j = 0; j < nodeCount; j++)
            {
                string val = parts[j + 1].Trim();
                if (val == "-" || string.IsNullOrEmpty(val))
                {
                    paths[i, j] = 0; // нет пути
                }
                else if (int.TryParse(val, out int nextId))
                {
                    paths[i, j] = nextId; // сохраняем ID напрямую
                }
                else
                {
                    paths[i, j] = 0;
                }
            }
        }

        // Диагональ — 0 (нет пути к себе)
        for (int i = 0; i < nodeCount; i++)
            paths[i, i] = 0;

        return paths;
    }

    public event Action? GraphUpdated;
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
    public void UpdateGraph()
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
        LoadEdgesParametersFromFile();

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
        GraphUpdated?.Invoke();
        UpdateNetworkMetrics(Graph);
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
            if (N == 0) return;

            // Sorted nodes by Id → index 0..N-1 matches matrix rows/columns
            var nodes = graph.Nodes.OrderBy(n => n.Id).ToList();

            // Reset all edge flows
            foreach (var edge in graph.Edges)
                edge.Flow = 0;

            const int MaxSteps = 1000;

                for (int srcIdx = 0; srcIdx < N; srcIdx++)
                {
                int srcId = nodes[srcIdx].Id;
                    for (int dstIdx = srcIdx + 1; dstIdx < N; dstIdx++)  // <-- только dst > src
                    {
                        double lambdaForward = loadMatrix[srcIdx, dstIdx];
                        double lambdaBackward = loadMatrix[dstIdx, srcIdx];

                        double lambda = lambdaForward; // или (lambdaForward + lambdaBackward)/2, в зависимости от смысла

                        if (lambda <= 1e-9) continue;

                    int currentIdx = srcIdx;
                    int steps = 0;
                    bool pathValid = true;

                    while (currentIdx != dstIdx && steps < MaxSteps)
                    {
                        int nextId = pathsMatrix[currentIdx, dstIdx];

                        if (nextId <= 0)
                        {
                            Console.WriteLine($"[Flows] No route from node {srcId} to node {nodes[dstIdx].Id}. Traffic λ = {lambda} ignored.");
                            pathValid = false;
                            break;
                        }

                        int currentId = nodes[currentIdx].Id;

                        bool edgeExists = graph.Edges.Any(e =>
                            (e.From.Id == currentId && e.To.Id == nextId) ||
                            (e.From.Id == nextId && e.To.Id == currentId));

                        if (!edgeExists)
                        {
                            Console.WriteLine($"[Flows] Missing edge {currentId} — {nextId} on path {srcId} → {nodes[dstIdx].Id}. Traffic ignored.");
                            pathValid = false;
                            break;
                        }

                        int nextIdx = nodes.FindIndex(n => n.Id == nextId);
                        if (nextIdx == -1)
                        {
                            Console.WriteLine($"[Flows] Node with Id={nextId} not found in graph (route {srcId} → {nodes[dstIdx].Id}).");
                            pathValid = false;
                            break;
                        }

                        currentIdx = nextIdx;
                        steps++;

                        if (steps > N + 5)
                        {
                            Console.WriteLine($"[Flows] Loop detected in route from {srcId} to {nodes[dstIdx].Id}. Traffic ignored.");
                            pathValid = false;
                            break;
                        }
                    }

                    if (steps >= MaxSteps)
                    {
                        Console.WriteLine($"[Flows] Max steps exceeded on route {srcId} → {nodes[dstIdx].Id}. Possible infinite loop.");
                        pathValid = false;
                    }

                    if (pathValid && currentIdx == dstIdx)
                    {
                        currentIdx = srcIdx;
                        steps = 0;

                        while (currentIdx != dstIdx && steps < MaxSteps)
                        {
                            int nextId = pathsMatrix[currentIdx, dstIdx];
                            int currentId = nodes[currentIdx].Id;

                            var edge = graph.Edges.FirstOrDefault(e =>
                                (e.From.Id == currentId && e.To.Id == nextId) ||
                                (e.From.Id == nextId && e.To.Id == currentId));

                            if (edge != null)
                            {
                                edge.Flow += lambda;
                            }

                            int nextIdx = nodes.FindIndex(n => n.Id == nextId);
                            if (nextIdx == -1) break;

                            currentIdx = nextIdx;
                            steps++;
                        }
                    }
                    else if (!pathValid)
                    {
                        Console.WriteLine($"[Flows] Packet from {srcId} to {nodes[dstIdx].Id} cannot be delivered (λ = {lambda}). Flow not added to any edge.");
                    }
                }
            }
            ComputeDelays(graph);
            UpdateNetworkMetrics(graph);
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
        SaveEdgesParametersToFile();
        UpdateNetworkMetrics(Graph);
    }

    /// <summary>
    /// Загружает рёбра графа из CSV-файла. Из матрицы next-hop (где прямое ребро: nextHop[i,j] == Id_j и i != j)
    /// </summary>
    /// <param name="path">Путь к файлу paths.csv.</param>
    /// <param name="nodes">Список узлов.</param>
    /// <returns>Список рёбер.</returns>
    /// <remarks>
    /// Формат CSV:  
    /// - Первая строка — заголовок с номерами узлов.  
    /// - Каждая последующая строка:  
    ///   - Первый элемент — ID исходного узла.  
    ///   - Остальные элементы — ID целевых узлов или "-", если ребра нет.  
    /// </remarks>
    private List<Edge> LoadEdgesFromFile(string path, ObservableCollection<Node> inputNodes)
    {
        var edges = new List<Edge>();
        if (!File.Exists(path)) return edges;

        var nodes = inputNodes.OrderBy(n => n.Id).ToList();
        int N = nodes.Count;
        if (N == 0) return edges;

        var lines = File.ReadAllLines(path, System.Text.Encoding.UTF8);
        if (lines.Length <= 1) return edges;

        var nextHop = new int[N, N];

        int rowsRead = Math.Min(N, lines.Length - 1);
        for (int i = 0; i < rowsRead; i++)
        {
            var parts = lines[i + 1].Split(';', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < N + 1) continue;

            for (int j = 0; j < N; j++)
            {
                string val = parts[j + 1].Trim();
                if (val == "-" || val == "" || val == "0")
                    nextHop[i, j] = 0;
                else if (int.TryParse(val, out int nextId))
                    nextHop[i, j] = nextId;
            }
        }

        // Извлекаем прямые рёбра (только в одном направлении, чтобы избежать дубликатов)
        for (int i = 0; i < N; i++)
        {
            for (int j = i + 1; j < N; j++)  // j > i — гарантируем один порядок
            {
                // Проверяем, есть ли прямое соединение в любую сторону
                if (nextHop[i, j] == nodes[j].Id || nextHop[j, i] == nodes[i].Id)
                {
                    var from = nodes[i];
                    var to = nodes[j];
                    // Добавляем всегда от меньшего Id к большему (для единообразия)
                    if (from.Id > to.Id)
                    {
                        var temp = from;
                        from = to;
                        to = temp;
                    }

                    if (!edges.Any(e => (e.From == from && e.To == to) || (e.From == to && e.To == from)))
                    {
                        edges.Add(new Edge { From = from, To = to });
                    }
                }
            }
        }

        return edges;
    }
    /// <summary>
    /// Вычисляет матрицу следующего узла (next-hop) для всех пар источника и приёмника с использованием BFS.
    /// Используется для корректного заполнения paths.csv.
    /// </summary>
    /// <param name="nodes">Упорядоченный список узлов.</param>
    /// <param name="edges">Список рёбер графа.</param>
    /// <returns>Матрица next-hop, где элемент [i,j] — ID следующего узла от i к j (или 0, если пути нет).</returns>
    private int[,] ComputeNextHopMatrix(List<Node> nodes, IEnumerable<Edge> edges)
{
    int N = nodes.Count;
    var nextHop = new int[N, N];

    // Строим список смежности
    var adj = new List<int>[N];
    for (int i = 0; i < N; i++) adj[i] = new List<int>();

    foreach (var e in edges)
    {
        int u = nodes.FindIndex(n => n == e.From);
        int v = nodes.FindIndex(n => n == e.To);
        if (u >= 0 && v >= 0)
        {
            adj[u].Add(v);
            adj[v].Add(u);
        }
    }

    // BFS от каждого источника
    for (int src = 0; src < N; src++)
    {
        var parent = new int[N];
        Array.Fill(parent, -1);
        var visited = new bool[N];

        var queue = new Queue<int>();
        queue.Enqueue(src);
        visited[src] = true;

        while (queue.Count > 0)
        {
            int u = queue.Dequeue();
            foreach (int v in adj[u])
            {
                if (!visited[v])
                {
                    visited[v] = true;
                    parent[v] = u;
                    queue.Enqueue(v);
                }
            }
        }

        // Заполняем next-hop
        for (int dst = 0; dst < N; dst++)
        {
            if (dst == src)
            {
                nextHop[src, dst] = 0; // Диагональ — не заполняем здесь
                continue;
            }

            if (parent[dst] == -1)
            {
                nextHop[src, dst] = 0; // недостижим
                continue;
            }

            // Находим следующий узел от src к dst
            // Если есть прямое ребро src → dst, то next = dst
            // Иначе — первый узел на пути
            bool directEdge = adj[src].Contains(dst);
            if (directEdge)
            {
                nextHop[src, dst] = nodes[dst].Id; // ← КЛЮЧЕВОЕ ИСПРАВЛЕНИЕ
            }
            else
            {
                // Ищем первый узел после src на пути к dst
                int current = dst;
                while (parent[current] != src)
                {
                    current = parent[current];
                }
                nextHop[src, dst] = nodes[current].Id;
            }
        }
    }

    return nextHop;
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
    ///   - Остальные элементы: номер целевого узла, если ребро существует; "-", если рёбра нет.  
    /// Таким образом получается матрица смежности с номерами узлов вместо единиц.
    /// </remarks>
    public void SaveEdgesToFile(IEnumerable<Edge> edges, string path)
    {
        var nodes = Graph.Nodes.OrderBy(n => n.Id).ToList();
        int N = nodes.Count;

        if (N == 0)
        {
            File.WriteAllLines(path, new[] { ";" }, System.Text.Encoding.UTF8);
            return;
        }

        var lines = new List<string>();

        // Заголовок: -;1;2;3;4;5  ← ИСПРАВЛЕНО: первый столбец "-"
        lines.Add("-;" + string.Join(";", nodes.Select(n => n.Id)));

        // Вычисляем матрицу next-hop
        var nextHop = ComputeNextHopMatrix(nodes, edges);

        for (int i = 0; i < N; i++)
        {
            var row = new List<string> { nodes[i].Id.ToString() };

            for (int j = 0; j < N; j++)
            {
                int nextId = nextHop[i, j];

                if (i == j) // Диагональ
                {
                    row.Add("-");  // ← ИСПРАВЛЕНО: на диагонали всегда "-"
                }
                else if (nextId == 0)
                {
                    row.Add("-");  // Нет пути
                }
                else
                {
                    row.Add(nextId.ToString()); // Следующий узел на пути
                }
            }

            lines.Add(string.Join(";", row));
        }

        File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);
    }
    /// <summary>
    /// Сохраняет список узлов в CSV-файл (nodes.csv).
    /// Узлы сортируются по Id, координаты записываются с двумя знаками после запятой.
    /// </summary>
    /// <param name="nodesList">Коллекция узлов для сохранения.</param>
    /// <param name="path">Полный путь к файлу (обычно .../Data/nodes.csv).</param>
    /// <remarks>
    /// Формат файла:
    /// Первая строка — заголовок: "Номер;X;Y;Вес"
    /// Последующие строки: Id;X(xx.xx);Y(xx.xx);Weight
    /// Кодировка — UTF-8.
    /// </remarks>
    public void SaveNodesToFile(IEnumerable<Node> nodesList, string path)
    {
        var nodes = nodesList.OrderBy(n => n.Id).ToList();

        var lines = new List<string> { "Номер;X;Y;Вес" };
        lines.AddRange(nodes.Select(n => $"{n.Id};{n.X:F2};{n.Y:F2};{n.Weight}"));

        File.WriteAllLines(path, lines, System.Text.Encoding.UTF8);
    }
    /// <summary>
    /// Добавляет новый узел на холст по указанным координатам.
    /// Автоматически присваивает следующий уникальный Id и сохраняет изменения во все связанные файлы.
    /// </summary>
    /// <param name="x">Координата X нового узла (в пикселях/условных единицах холста).</param>
    /// <param name="y">Координата Y нового узла.</param>
    /// <remarks>
    /// Вызывается из представления (например, при двойном клике по холсту).
    /// После добавления узла обновляются:
    /// - nodes.csv (список узлов)
    /// - paths.csv (матрица маршрутов — через SaveEdgesToFile)
    /// - edges.csv (параметры рёбер — через SaveEdgesParametersToFile)
    /// </remarks>
    public void AddNode(double x, double y)
    {
        int newId = Graph.Nodes.Any() ? Graph.Nodes.Max(n => n.Id) + 1 : 1;

        var node = new Node
        {
            Id = newId,
            X = x,
            Y = y,
            Weight = 1
        };

        Graph.Nodes.Add(node);
        
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);

        string pathNodes = Path.Combine(dataDir, "nodes.csv");
        string pathEdges = Path.Combine(dataDir, "paths.csv");

        SaveNodesToFile(Graph.Nodes, pathNodes);
        SaveEdgesToFile(Graph.Edges, pathEdges);
        SaveEdgesParametersToFile();
    }
    /// <summary>
    /// Текущий выбранный узел в интерфейсе (например, при клике на узел).
    /// Используется для выделения, отображения свойств и операций удаления/редактирования.
    /// </summary>
    private Node? _selectedNode;
    /// <summary>
    /// Текущий выбранный узел в интерфейсе (например, при клике на узел).
    /// Используется для выделения, отображения свойств и операций удаления/редактирования.
    /// </summary>
    /// <remarks>
    /// При изменении свойства вызывается RaisePropertyChanged, что обновляет UI (цвет узла, панель свойств и т.д.).
    /// </remarks>
    public Node? SelectedNode
    {
        get => _selectedNode;
        set => this.RaiseAndSetIfChanged(ref _selectedNode, value);
    }
    
    /// <summary>
    /// Загружает варианты каналов из channels.csv, при отсутствии — создаёт шаблон
    /// </summary>
    private void LoadChannelOptions()
    {
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        string filePath = Path.Combine(dataDir, "channels.csv");

        ChannelOptions.Clear();

        if (!File.Exists(filePath))
        {
            CreateChannelTemplate(filePath);
        }

        try
        {
            var lines = File.ReadAllLines(filePath, System.Text.Encoding.UTF8);

            foreach (var line in lines)
            {
                var parts = line.Split(';', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2) continue;

                if (int.TryParse(parts[0].Trim(), out int capacity) &&
                    double.TryParse(parts[1].Trim(), out double cost))
                {
                    ChannelOptions.Add(new ChannelOption
                    {
                        CapacityBps = capacity,
                        Cost = cost
                    });
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка чтения channels.csv: {ex.Message}");
        }

        // Если после загрузки список пуст — создаём шаблон заново
        if (!ChannelOptions.Any())
        {
            CreateChannelTemplate(filePath);
        }

        // Выбираем первый по умолчанию
        if (SelectedChannel == null && ChannelOptions.Any())
        {
            SelectedChannel = ChannelOptions[0];
        }
    }

    /// <summary>
    /// Создаёт шаблонный файл channels.csv
    /// </summary>
    private void CreateChannelTemplate(string filePath)
    {
        var defaultChannels = new[]
        {
            "16;20",
            "32;40",
            "64;70",
            "128;100",
            "256;200"
        };

        File.WriteAllLines(filePath, defaultChannels, System.Text.Encoding.UTF8);
        LoadChannelOptions(); // сразу загружаем
    }
    
    /// <summary>
/// Сохраняет параметры рёбер (тип канала) в edges.csv
/// </summary>
public void SaveEdgesParametersToFile()
    {
        string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(dataDir);
        string filePath = Path.Combine(dataDir, "edges.csv");

        var lines = new List<string>();
        lines.Add("From;To;CapacityBps;CapacityCost"); // заголовок

        foreach (var edge in Graph.Edges)
        {
            lines.Add($"{edge.From.Id};{edge.To.Id};{edge.Capacity};{edge.CapacityCost}");
        }

        File.WriteAllLines(filePath, lines, System.Text.Encoding.UTF8);
    }

/// <summary>
/// Загружает параметры рёбер из edges.csv и применяет их
/// </summary>
/// <summary>
/// Загружает параметры рёбер из edges.csv и применяет их
/// Если файла нет — создаёт шаблон
/// </summary>
private void LoadEdgesParametersFromFile()
{
    string dataDir = Path.Combine(AppContext.BaseDirectory, "Data");
    string filePath = Path.Combine(dataDir, "edges.csv");

    if (!File.Exists(filePath))
    {
        CreateEdgesTemplate(filePath);
        return;
    }

    var lines = File.ReadAllLines(filePath, System.Text.Encoding.UTF8);
    if (lines.Length <= 1) // только заголовок или пусто
    {
        CreateEdgesTemplate(filePath);
        return;
    }

    var nodeById = Graph.Nodes.ToDictionary(n => n.Id, n => n);

    for (int i = 1; i < lines.Length; i++)
    {
        var parts = lines[i].Split(';', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 4) continue;

        if (!int.TryParse(parts[0], out int fromId) ||
            !int.TryParse(parts[1], out int toId) ||
            !double.TryParse(parts[2], out double capacity) ||
            !double.TryParse(parts[3], out double costPerUnit))
            continue;

        if (!nodeById.TryGetValue(fromId, out var fromNode) ||
            !nodeById.TryGetValue(toId, out var toNode))
            continue;

        var edge = Graph.Edges.FirstOrDefault(e =>
            (e.From == fromNode && e.To == toNode) ||
            (e.From == toNode && e.To == fromNode));

        if (edge != null)
        {
            edge.Capacity = capacity;
            edge.CapacityCost = costPerUnit;
        }
    }
}

/// <summary>
/// Создаёт шаблонный файл edges.csv с твоими значениями
/// </summary>
private void CreateEdgesTemplate(string filePath)
{
    var templateLines = new[]
    {
        "From;To;CapacityBps;CapacityCost",
        "1;2;64;4",
        "2;3;128;5",
        "2;4;32;3",
        "3;4;16;2"
    };

    File.WriteAllLines(filePath, templateLines, System.Text.Encoding.UTF8);
    
    // После создания — сразу загружаем (на случай, если узлы уже есть)
    LoadEdgesParametersFromFile();
}
/// <summary>
/// Вычисляет задержку передачи (T) на каждом ребре по формуле M/M/1
/// T = PacketSize / (Capacity - Flow)   (в секундах)
/// Если Flow >= Capacity — задержка считается бесконечной (или очень большой)
/// </summary>
private void ComputeDelays(GraphModel graph)
{
    if (graph.Edges.Count == 0) return;

    double p = PacketSize; // размер пакета в битах

    foreach (var edge in graph.Edges)
    {
        double capacity = edge.Capacity; // бит/с
        double flow = edge.Flow;         // бит/с

        if (capacity <= 0)
        {
            edge.T = double.PositiveInfinity;
            continue;
        }

        double remainingCapacity = capacity - flow;

        if (remainingCapacity <= 1e-6) // перегружено или почти
        {
            edge.T = double.PositiveInfinity; // или очень большое число, например 99999
        }
        else
        {
            edge.T = p / remainingCapacity; // в секундах
        }
    }
}
/// <summary>
/// Обновляет метрики сети: общую стоимость и среднюю задержку.
/// Вызывается после изменения потоков или параметров рёбер.
/// </summary>
/// <param name="graph">Модель графа.</param>
private void UpdateNetworkMetrics(GraphModel graph)
{
    // Суммарная стоимость сети
    TotalCost = graph.Edges.Sum(e => e.CapacityCost);

    // Средняя задержка (игнорируем бесконечные задержки)
    var finiteDelays = graph.Edges
        .Select(e => e.T)
        .Where(t => t > 0 && double.IsFinite(t))
        .ToList();

    if (finiteDelays.Any())
    {
        AverageDelay = finiteDelays.Average();
    }
    else
    {
        AverageDelay = 0;
    }

   }
}
