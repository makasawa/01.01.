namespace TransportApp;

public class TransportTask
{
    public int[][] Cost { get; set; } = [[40,19,25,25,35], [49,26,27,18,38], [46,27,36,40,45]];
    public int[] Supply { get; set; } = [230,250,170];
    public int[] Demand { get; set; } = [140,90,160,110,150];
}

public class TransportSolver
{
    private readonly TransportTask task;
    private readonly int[,] plan = new int[3,5];
    private readonly bool[,] basis = new bool[3,5];

    public TransportSolver(TransportTask data)
    {
        task = data;
        if (data.Supply.Sum() != data.Demand.Sum())
            throw new ArgumentException("Сумма запасов должна совпадать с суммой потребностей.");
    }

    public long Total()
    {
        long sum = 0;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 5; j++)
                sum += (long)plan[i,j] * task.Cost[i][j];
        return sum;
    }

    public int[,] Build(bool cheapest)
    {
        Array.Clear(plan);
        Array.Clear(basis);
        int[] a = task.Supply.ToArray(), b = task.Demand.ToArray();
        while (a.Sum() > 0)
        {
            // Первая доступная клетка соответствует северо-западному углу.
            int r = -1, c = -1;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 5; j++)
                    if (a[i] > 0 && b[j] > 0 && (r < 0 || cheapest && task.Cost[i][j] < task.Cost[r][c]))
                    {
                        r = i;
                        c = j;
                    }
            plan[r,c] = Math.Min(a[r], b[c]);
            basis[r,c] = true;
            a[r] -= plan[r,c];
            b[c] -= plan[r,c];
        }
        return (int[,])plan.Clone();
    }

    // В графе базиса вершины 0..2 - поставщики, 3..7 - потребители.
    private bool Path(int from, int to, int previous, List<(int,int)> cells)
    {
        if (from == to) return true;
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 5; j++)
            {
                if (!basis[i,j]) continue;
                int next = from == i ? j + 3 : from == j + 3 ? i : -1;
                if (next < 0 || next == previous) continue;
                cells.Add((i,j));
                if (Path(next, to, from, cells)) return true;
                cells.RemoveAt(cells.Count - 1);
            }
        return false;
    }

    public int[,] Optimize(List<string> steps)
    {
        // Дополняем вырожденный план нулевыми клетками без циклов.
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 5; j++)
                if (!Path(i, j + 3, -1, [])) basis[i,j] = true;

        for (int step = 1; step <= 1000; step++)
        {
            long?[] u = [0,null,null], v = new long?[5];
            for (int pass = 0; pass < 8; pass++)
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 5; j++)
                        if (basis[i,j])
                        {
                            u[i] ??= task.Cost[i][j] - v[j];
                            v[j] ??= task.Cost[i][j] - u[i];
                        }

            int r = -1, c = -1;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 5; j++)
                    if (r < 0 && task.Cost[i][j] < u[i] + v[j])
                    {
                        r = i;
                        c = j;
                    }
            if (r < 0)
            {
                steps.Add($"u = ({string.Join(", ",u)})    v = ({string.Join(", ",v)})");
                return (int[,])plan.Clone();
            }

            // Вдоль пути чередуются знаки минус и плюс.
            List<(int i,int j)> path = [];
            Path(r, c + 3, -1, path);
            var leave = path.Where((cell,k) => k % 2 == 0)
                .OrderBy(cell => plan[cell.i,cell.j]).ThenBy(cell => cell).First();
            int amount = plan[leave.i,leave.j];
            for (int k = 0; k < path.Count; k++)
            {
                var (i,j) = path[k];
                plan[i,j] += k % 2 == 0 ? -amount : amount;
            }
            plan[r,c] = amount;
            basis[r,c] = true;
            basis[leave.i,leave.j] = false;
            steps.Add($"{step}.  А{r+1} → В{c+1}    Сдвиг {amount} т    Затраты {Total()}");
        }
        throw new ArgumentException("Превышен предел итераций.");
    }
}
