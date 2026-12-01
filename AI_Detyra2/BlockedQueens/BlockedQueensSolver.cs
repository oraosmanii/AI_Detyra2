using System.Diagnostics;
using System.Text;

namespace AI_Detyra2.BlockedQueens;

public enum Heuristic
{
    H1RemainingQueens,
    H2LostCells,
    H3ForwardCheck,
    HAdmissible,
}

public sealed class BlockedQueensSolver
{
    private const int Infinity = int.MaxValue / 4;

    private readonly int _n;
    private readonly bool[,] _blocked;

    public long NodesExpanded { get; private set; }
    public long NodesGenerated { get; private set; }
    public TimeSpan Elapsed { get; private set; }
    public bool LimitReached { get; private set; }

    public BlockedQueensSolver(int n, bool[,] blocked)
    {
        _n = n;
        _blocked = blocked;
    }

    private sealed record Node(int[] Cols, int G);

    public int[]? Solve(Heuristic h, long nodeLimit = 2_000_000)
    {
        var sw = Stopwatch.StartNew();
        NodesExpanded = NodesGenerated = 0;
        LimitReached = false;

        var open = new PriorityQueue<Node, (int f, int negG, int tie, long seq)>();
        long seq = 0;
        var root = new Node(Array.Empty<int>(), 0);
        var (h0, t0) = Evaluate(root.Cols, h);
        if (h0 < Infinity) open.Enqueue(root, (h0, 0, t0, seq++));

        int[]? result = null;
        while (open.Count > 0)
        {
            var node = open.Dequeue();
            if (node.G == _n) { result = node.Cols; break; }

            NodesExpanded++;
            if (NodesExpanded > nodeLimit) { LimitReached = true; break; }

            int row = node.G;
            for (int c = 0; c < _n; c++)
            {
                if (!IsFree(node.Cols, row, c)) continue;
                var cols = new int[row + 1];
                node.Cols.CopyTo(cols, 0);
                cols[row] = c;
                NodesGenerated++;

                var (hv, tie) = Evaluate(cols, h);
                if (hv >= Infinity) continue;
                int g = row + 1;
                open.Enqueue(new Node(cols, g), (g + hv, -g, tie, seq++));
            }
        }

        Elapsed = sw.Elapsed;
        return result;
    }

    private bool IsFree(int[] cols, int row, int col)
    {
        if (_blocked[row, col]) return false;
        for (int r = 0; r < cols.Length; r++)
        {
            int c = cols[r];
            if (c == col || Math.Abs(c - col) == row - r) return false;
        }
        return true;
    }

    private (int h, int tie) Evaluate(int[] cols, Heuristic h)
    {
        int k = cols.Length, remaining = _n - k;
        if (h == Heuristic.H1RemainingQueens) return (remaining, 0);

        int freeCells = 0;
        bool deadRow = false;
        var freeColumns = new bool[_n];
        for (int r = k; r < _n; r++)
        {
            int rowFree = 0;
            for (int c = 0; c < _n; c++)
            {
                if (!IsFree(cols, r, c)) continue;
                rowFree++;
                freeColumns[c] = true;
            }
            freeCells += rowFree;
            if (rowFree == 0) deadRow = true;
        }
        int lostCells = remaining * _n - freeCells;

        switch (h)
        {
            case Heuristic.H2LostCells:
                return (lostCells, 0);
            case Heuristic.H3ForwardCheck:
                return (deadRow ? Infinity : remaining, 0);
            default:
                int usableColumns = freeColumns.Count(x => x);
                bool dead = deadRow || usableColumns < remaining;
                return (dead ? Infinity : remaining, lostCells);
        }
    }


    public static bool[,] RandomBoard(int n, int percent, int seed)
    {
        var rnd = new Random(seed);
        var b = new bool[n, n];
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
                b[r, c] = rnd.Next(100) < percent;
        return b;
    }

    public static string Format(int n, bool[,] blocked, int[]? cols)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < n; r++)
        {
            for (int c = 0; c < n; c++)
                sb.Append(cols != null && r < cols.Length && cols[r] == c ? " Q" : blocked[r, c] ? " #" : " .");
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static bool IsValid(int n, bool[,] blocked, int[] cols)
    {
        if (cols.Length != n) return false;
        for (int r = 0; r < n; r++)
        {
            if (blocked[r, cols[r]]) return false;
            for (int q = 0; q < r; q++)
                if (cols[q] == cols[r] || Math.Abs(cols[q] - cols[r]) == r - q) return false;
        }
        return true;
    }
}
