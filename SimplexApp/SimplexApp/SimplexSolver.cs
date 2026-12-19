namespace SimplexApp;

public class SimplexTask
{
    public decimal[] C { get; set; } = [8, 7, 6];
    public decimal[][] A { get; set; } = [[2, 3, 4], [1, 4, 5], [3, 4, 2]];
    public decimal[] B { get; set; } = [780, 850, 790];
    public bool Min { get; set; }
}

public static class SimplexSolver
{
    // Начальный базис составляют остатки ресурсов. Все ограничения имеют вид Ax <= b.
    public static decimal[] Solve(SimplexTask task, List<string> steps)
    {
        int n = task.C.Length, m = task.B.Length;
        int last = n + m;
        decimal[,] t = new decimal[m + 1, last + 1];
        int[] basis = new int[m];
        for (int i = 0; i < m; i++)
        {
            if (task.B[i] < 0) throw new ArgumentException("Запас ресурса не может быть отрицательным.");
            for (int j = 0; j < n; j++) t[i, j] = task.A[i][j];
            basis[i] = n + i;
            t[i, n + i] = 1;
            t[i, last] = task.B[i];
        }
        for (int j = 0; j < n; j++)
            t[m, j] = task.Min ? task.C[j] : -task.C[j];

        const decimal eps = 0.000000000001m;
        string Name(int k) => k < n ? $"x{k + 1}" : $"s{k - n + 1}";
        for (int step = 1; step <= 1000; step++)
        {
            int col = 0;
            while (col < last && t[m, col] >= -eps) col++;
            if (col == last)
            {
                decimal[] x = new decimal[n];
                for (int i = 0; i < m; i++)
                    if (basis[i] < n) x[basis[i]] = t[i, last];
                return x;
            }

            // Выбираем минимальное отношение запаса к положительному коэффициенту.
            int row = -1;
            decimal best = 0;
            for (int i = 0; i < m; i++)
            {
                if (t[i, col] <= eps) continue;
                decimal ratio = t[i, last] / t[i, col];
                if (row < 0 || ratio < best || ratio == best && basis[i] < basis[row])
                {
                    best = ratio;
                    row = i;
                }
            }
            if (row < 0) throw new ArgumentException("Целевая функция не ограничена.");

            decimal pivot = t[row, col];
            steps.Add($"{step}.  {Name(basis[row])} → {Name(col)}    Опорный элемент {pivot:0.####}");
            basis[row] = col;
            for (int j = 0; j <= last; j++) t[row, j] /= pivot;
            for (int i = 0; i <= m; i++)
            {
                if (i == row) continue;
                decimal factor = t[i, col];
                for (int j = 0; j <= last; j++) t[i, j] -= factor * t[row, j];
            }
        }
        throw new ArgumentException("Превышен предел итераций.");
    }
}
