using Microsoft.Win32;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace TransportApp;

public partial class MainWindow : Window
{
    private TextBox[,] boxes = new TextBox[0,0];
    private readonly List<int[,]> plans = [];
    private readonly Brush green = new SolidColorBrush(Color.FromRgb(0,119,109));

    public MainWindow()
    {
        InitializeComponent();
        FillTransport(new TransportTask());
    }

    private void Example(object sender, RoutedEventArgs e)
    {
        FillTransport(new TransportTask());
    }

    private void FillTransport(TransportTask t)
    {
        if (t.Cost?.Length != 3 || t.Cost.Any(row => row?.Length != 5)
            || t.Supply?.Length != 3 || t.Demand?.Length != 5)
            throw new ArgumentException("Ожидается таблица 3 × 5.");
        Build();
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 5; j++) boxes[i,j].Text = t.Cost[i][j].ToString();
            boxes[i,5].Text = t.Supply[i].ToString();
        }
        for (int j = 0; j < 5; j++) boxes[3,j].Text = t.Demand[j].ToString();
    }

    private void Cell(UniformGrid grid, string text, bool header = false)
    {
        grid.Children.Add(new TextBlock {
            Text = text, TextAlignment = TextAlignment.Center, Padding = new Thickness(3,7,3,7),
            Background = header ? new SolidColorBrush(Color.FromRgb(226,241,242)) : Brushes.WhiteSmoke,
            Foreground = header ? green : Foreground, Margin = new Thickness(1),
            FontWeight = header ? FontWeights.SemiBold : FontWeights.Normal
        });
    }

    private void Build()
    {
        const int m = 4, n = 6;
        ResetOutput(this, new RoutedEventArgs());
        Fields.Children.Clear();
        Fields.Columns = n + 1;
        Fields.MinWidth = 65 * (n + 1);
        boxes = new TextBox[m,n];
        Cell(Fields, "", true);
        for (int j = 1; j < n; j++) Cell(Fields, $"В{j}", true);
        Cell(Fields, "Запас", true);
        for (int i = 0; i < m; i++)
        {
            string label = i == 3 ? "Спрос" : $"А{i+1}";
            Cell(Fields, label, true);
            for (int j = 0; j < n; j++)
            {
                var box = new TextBox();
                if (j == n - 1 && i == 3) box.Visibility = Visibility.Hidden;
                box.TextChanged += ResetOutput;
                boxes[i,j] = box;
                Fields.Children.Add(box);
            }
        }
    }

    private void ResetOutput(object sender, RoutedEventArgs e)
    {
        Answer.Foreground = green;
        Answer.Text = "Введите данные и нажмите «Решить»";
        Plans.Visibility = Visibility.Collapsed;
        Plans.Items.Clear();
        plans.Clear();
        Result.Children.Clear();
        Notes.Text = "";
    }

    private void ClearFields(object sender, RoutedEventArgs e)
    {
        foreach (TextBox box in boxes) box.Clear();
        boxes[0,0].Focus();
    }

    private int Number(int i, int j)
    {
        if (int.TryParse(boxes[i,j].Text, out int x) && x >= 0 && x <= 100000000)
            return x;
        boxes[i,j].Focus();
        throw new ArgumentException($"Строка {i+1}, столбец {j+1}. Введите целое число от 0 до 100 000 000.");
    }

    private TransportTask ReadTransport()
    {
        var t = new TransportTask();
        for (int i = 0; i < 3; i++)
        {
            t.Supply[i] = Number(i,5);
            for (int j = 0; j < 5; j++) t.Cost[i][j] = Number(i,j);
        }
        for (int j = 0; j < 5; j++) t.Demand[j] = Number(3,j);
        return t;
    }

    private void Solve(object sender, RoutedEventArgs e)
    {
        ResetOutput(sender,e);
        try
        {
            SolveTransport();
        }
        catch (Exception ex) { Error(ex); }
    }

    private void SolveTransport()
    {
        var solver = new TransportSolver(ReadTransport());
        plans.Add(solver.Build(false));
        long first = solver.Total();
        plans.Add(solver.Build(true));
        long second = solver.Total();
        if (first < second) solver.Build(false);
        List<string> steps = [];
        plans.Add(solver.Optimize(steps));
        Answer.Text = $"Минимальные затраты   {solver.Total()}";
        Plans.Items.Add($"Северо-западный угол   ·   {first}");
        Plans.Items.Add($"Минимальные элементы   ·   {second}");
        Plans.Items.Add($"Метод потенциалов   ·   {solver.Total()}");
        Plans.Visibility = Visibility.Visible;
        Plans.SelectedIndex = 2;
        Notes.Text = $"Северо-западный угол   {first}\nМинимальные элементы   {second}\n" +
            $"Экономия от оптимизации   {Math.Min(first,second)-solver.Total()}\n\n" + string.Join("\n",steps);
    }

    private void ShowPlan(object sender, SelectionChangedEventArgs e)
    {
        if (Plans.SelectedIndex < 0) return;
        int[,] plan = plans[Plans.SelectedIndex];
        Result.Children.Clear();
        Result.Columns = 6;
        Cell(Result,"т",true);
        for (int j = 1; j <= 5; j++) Cell(Result,$"В{j}",true);
        for (int i = 0; i < 3; i++)
        {
            Cell(Result,$"А{i+1}",true);
            for (int j = 0; j < 5; j++) Cell(Result,plan[i,j].ToString());
        }
    }

    private void Error(Exception ex)
    {
        ResetOutput(this,new RoutedEventArgs());
        Answer.Foreground = Brushes.Firebrick;
        Answer.Text = ex is ArgumentException ? ex.Message : "Проверьте формат файла, доступ к нему и величины чисел.";
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        try
        {
            var data = ReadTransport();
            var dialog = new SaveFileDialog { Filter = "JSON|*.json", FileName = "transport" };
            if (dialog.ShowDialog() != true) return;
            File.WriteAllText(dialog.FileName, JsonSerializer.Serialize(data,new JsonSerializerOptions { WriteIndented = true }));
            Notes.Text += "\nДанные сохранены.";
        }
        catch (Exception ex) { Error(ex); }
    }

    private void Open(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "JSON|*.json" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            string json = File.ReadAllText(dialog.FileName);
            using var doc = JsonDocument.Parse(json);
            foreach (string key in new[] {"Cost","Supply","Demand"})
                if (!doc.RootElement.TryGetProperty(key,out _)) throw new ArgumentException("Выберите файл для текущей задачи.");
            FillTransport(JsonSerializer.Deserialize<TransportTask>(json)!);
        }
        catch (Exception ex) { Error(ex); }
    }
}
