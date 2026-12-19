using Microsoft.Win32;
using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace SimplexApp;

public partial class MainWindow : Window
{
    private bool updating;
    private TextBox[,] boxes = new TextBox[0,0];
    private readonly Brush green = new SolidColorBrush(Color.FromRgb(0,119,109));

    public MainWindow()
    {
        InitializeComponent();
        Vars.ItemsSource = Rows.ItemsSource = Enumerable.Range(1, 10);
        FillSimplex(new SimplexTask());
    }

    private void Example(object sender, RoutedEventArgs e)
    {
        FillSimplex(new SimplexTask());
    }

    private void FillSimplex(SimplexTask t)
    {
        int n = t.C?.Length ?? 0, m = t.B?.Length ?? 0;
        if (n < 1 || n > 10 || m < 1 || m > 10 || t.A?.Length != m || t.A.Any(row => row?.Length != n))
            throw new ArgumentException("Проверьте размер матрицы и длину векторов.");
        updating = true;
        Vars.SelectedIndex = n - 1;
        Rows.SelectedIndex = m - 1;
        Goal.SelectedIndex = t.Min ? 1 : 0;
        updating = false;
        Build(m + 1, n + 1);
        for (int j = 0; j < n; j++) boxes[0,j].Text = t.C![j].ToString();
        for (int i = 0; i < m; i++)
        {
            for (int j = 0; j < n; j++) boxes[i+1,j].Text = t.A[i][j].ToString();
            boxes[i+1,n].Text = t.B![i].ToString();
        }
    }

    private void ResizeTable(object sender, SelectionChangedEventArgs e)
    {
        if (!updating) Build(Rows.SelectedIndex + 2, Vars.SelectedIndex + 2);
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

    private void Build(int m, int n)
    {
        ResetOutput(this, new RoutedEventArgs());
        Fields.Children.Clear();
        Fields.Columns = n + 1;
        Fields.MinWidth = 65 * (n + 1);
        boxes = new TextBox[m,n];
        Cell(Fields, "", true);
        for (int j = 1; j < n; j++) Cell(Fields, $"x{j}", true);
        Cell(Fields, "Запас", true);
        for (int i = 0; i < m; i++)
        {
            string label = i == 0 ? "F" : $"№ {i}";
            Cell(Fields, label, true);
            for (int j = 0; j < n; j++)
            {
                var box = new TextBox();
                if (j == n - 1 && i == 0) box.Visibility = Visibility.Hidden;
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
        Result.Children.Clear();
        Notes.Text = "";
    }

    private void ClearFields(object sender, RoutedEventArgs e)
    {
        foreach (TextBox box in boxes) box.Clear();
        boxes[0,0].Focus();
    }

    private decimal Number(int i, int j)
    {
        string s = boxes[i,j].Text.Trim().Replace(',', '.');
        if (decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out decimal x) && Math.Abs(x) <= 100000000
            && decimal.Round(x, 6) == x) return x;
        boxes[i,j].Focus();
        throw new ArgumentException($"Строка {i+1}, столбец {j+1}. " +
            "Введите число до 100 000 000 по модулю, до 6 знаков после запятой.");
    }

    private SimplexTask ReadSimplex()
    {
        int n = Vars.SelectedIndex + 1, m = Rows.SelectedIndex + 1;
        var t = new SimplexTask { C = new decimal[n], B = new decimal[m], A = new decimal[m][], Min = Goal.SelectedIndex == 1 };
        for (int j = 0; j < n; j++) t.C[j] = Number(0,j);
        for (int i = 0; i < m; i++)
        {
            t.A[i] = new decimal[n];
            t.B[i] = Number(i+1,n);
            for (int j = 0; j < n; j++) t.A[i][j] = Number(i+1,j);
        }
        return t;
    }

    private void Solve(object sender, RoutedEventArgs e)
    {
        ResetOutput(sender,e);
        try
        {
            SolveSimplex();
        }
        catch (Exception ex) { Error(ex); }
    }

    private void SolveSimplex()
    {
        var t = ReadSimplex();
        List<string> steps = [];
        decimal[] x = SimplexSolver.Solve(t,steps);
        decimal f = 0;
        for (int j = 0; j < x.Length; j++) f += t.C[j] * x[j];
        Answer.Text = (t.Min ? "Минимум" : "Максимум") + $"   F = {f:0.######}";
        Result.Columns = 3;
        foreach (string h in new[] {"Ресурс","Расход","Остаток"}) Cell(Result,h,true);
        for (int i = 0; i < t.B.Length; i++)
        {
            decimal used = 0;
            for (int j = 0; j < x.Length; j++) used += x[j] * t.A[i][j];
            Cell(Result,$"№ {i+1}");
            Cell(Result,$"{used:0.######}");
            Cell(Result,$"{t.B[i]-used:0.######}");
        }
        Notes.Text = "Оптимальный план\n" + string.Join("     ", x.Select((v,j) => $"x{j+1} = {v:0.######}"))
            + "\n\nЗамены в базисе\n" + (steps.Count == 0 ? "Начальный план оптимален." : string.Join("\n",steps));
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
            var data = ReadSimplex();
            var dialog = new SaveFileDialog { Filter = "JSON|*.json", FileName = "simplex" };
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
            foreach (string key in new[] {"A","B","C"})
                if (!doc.RootElement.TryGetProperty(key,out _)) throw new ArgumentException("Выберите файл для текущей задачи.");
            FillSimplex(JsonSerializer.Deserialize<SimplexTask>(json)!);
        }
        catch (Exception ex) { Error(ex); }
    }
}
