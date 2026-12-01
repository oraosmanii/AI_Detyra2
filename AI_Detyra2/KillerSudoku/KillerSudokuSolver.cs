using System.Diagnostics;
using System.Numerics;
using System.Text;

namespace AI_Detyra2.KillerSudoku;

public sealed record Cage(int Sum, int[] Cells);

public sealed class KillerSudokuSolver
{
    private const int All = 0x1FF;

    private readonly Cage[] _cages;
    private readonly int[] _cageOf = new int[81];
    private readonly int[][] _peers = new int[81][];
    private readonly List<int>[] _combos;

    public long Nodes { get; private set; }
    public long Backtracks { get; private set; }
    public TimeSpan Elapsed { get; private set; }
    public int SolutionsFound { get; private set; }

    public KillerSudokuSolver(Cage[] cages)
    {
        _cages = cages;
        Array.Fill(_cageOf, -1);
        for (int i = 0; i < cages.Length; i++)
            foreach (int c in cages[i].Cells) _cageOf[c] = i;
        if (_cageOf.Any(x => x < 0)) throw new ArgumentException("Çdo qelizë duhet të jetë në një kafaz.");

        for (int cell = 0; cell < 81; cell++)
        {
            int r = cell / 9, c = cell % 9, br = r / 3 * 3, bc = c / 3 * 3;
            var p = new HashSet<int>();
            for (int i = 0; i < 9; i++) { p.Add(r * 9 + i); p.Add(i * 9 + c); p.Add((br + i / 3) * 9 + bc + i % 3); }
            foreach (int x in cages[_cageOf[cell]].Cells) p.Add(x);
            p.Remove(cell);
            _peers[cell] = p.ToArray();
        }

        _combos = cages.Select(cg => Enumerable.Range(1, All)
            .Where(m => BitOperations.PopCount((uint)m) == cg.Cells.Length && MaskSum(m) == cg.Sum)
            .ToList()).ToArray();
    }

    private static int MaskSum(int m) { int s = 0; for (int d = 0; d < 9; d++) if ((m >> d & 1) != 0) s += d + 1; return s; }

    public int[]? Solve(int maxSolutions = 1)
    {
        var sw = Stopwatch.StartNew();
        Nodes = Backtracks = SolutionsFound = 0;

        var dom = new int[81];
        Array.Fill(dom, All);
        int[]? first = null;
        if (Enumerable.Range(0, _cages.Length).All(i => ReviseCage(dom, i)))
            Search(dom, maxSolutions, ref first);

        Elapsed = sw.Elapsed;
        return first;
    }

    private bool Search(int[] dom, int maxSolutions, ref int[]? first)
    {
        Nodes++;
        int best = -1, bestCount = 10;
        for (int i = 0; i < 81; i++)
        {
            int cnt = BitOperations.PopCount((uint)dom[i]);
            if (cnt > 1 && cnt < bestCount) { best = i; bestCount = cnt; }
        }
        if (best < 0)
        {
            SolutionsFound++;
            first ??= dom.Select(m => BitOperations.TrailingZeroCount(m) + 1).ToArray();
            return SolutionsFound >= maxSolutions;
        }

        for (int m = dom[best]; m != 0; m &= m - 1)
        {
            int bit = m & -m;
            var next = (int[])dom.Clone();
            if (Assign(next, best, bit) && Search(next, maxSolutions, ref first)) return true;
        }
        Backtracks++;
        return false;
    }

    private bool Assign(int[] dom, int cell, int bit)
    {
        var queue = new Queue<(int cell, int bit)>();
        dom[cell] = bit;
        queue.Enqueue((cell, bit));
        while (queue.Count > 0)
        {
            var (c, b) = queue.Dequeue();
            foreach (int p in _peers[c])
            {
                if ((dom[p] & b) == 0) continue;
                dom[p] &= ~b;
                if (dom[p] == 0) return false;
                if (BitOperations.PopCount((uint)dom[p]) == 1) queue.Enqueue((p, dom[p]));
            }
            var before = (int[])dom.Clone();
            if (!ReviseCage(dom, _cageOf[c])) return false;
            foreach (int x in _cages[_cageOf[c]].Cells)
                if (dom[x] != before[x] && BitOperations.PopCount((uint)dom[x]) == 1) queue.Enqueue((x, dom[x]));
        }
        return true;
    }

    private bool ReviseCage(int[] dom, int cageIndex)
    {
        var cells = _cages[cageIndex].Cells;
        int fixedMask = 0, union = 0;
        foreach (int c in cells)
        {
            union |= dom[c];
            if (BitOperations.PopCount((uint)dom[c]) == 1) fixedMask |= dom[c];
        }

        int allowed = 0;
        foreach (int combo in _combos[cageIndex])
            if ((combo & fixedMask) == fixedMask && (combo & ~union) == 0) allowed |= combo;
        if (allowed == 0) return false;

        foreach (int c in cells)
        {
            dom[c] &= allowed;
            if (dom[c] == 0) return false;
        }
        return true;
    }


    public static Cage[] Parse(string[] layout, IReadOnlyDictionary<char, int> sums)
    {
        var cells = new Dictionary<char, List<int>>();
        for (int r = 0; r < 9; r++)
            for (int c = 0; c < 9; c++)
            {
                char id = layout[r][c];
                if (!cells.TryGetValue(id, out var list)) cells[id] = list = new List<int>();
                list.Add(r * 9 + c);
            }
        return cells.Select(kv => new Cage(sums[kv.Key], kv.Value.ToArray())).ToArray();
    }

    public static string Format(int[] grid)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < 9; r++)
        {
            if (r % 3 == 0) sb.AppendLine("+-------+-------+-------+");
            for (int c = 0; c < 9; c++)
            {
                if (c % 3 == 0) sb.Append("| ");
                sb.Append(grid[r * 9 + c]).Append(' ');
            }
            sb.AppendLine("|");
        }
        sb.AppendLine("+-------+-------+-------+");
        return sb.ToString();
    }

    public static bool IsValid(Cage[] cages, int[] g)
    {
        for (int i = 0; i < 9; i++)
        {
            var row = Enumerable.Range(0, 9).Select(k => g[i * 9 + k]);
            var col = Enumerable.Range(0, 9).Select(k => g[k * 9 + i]);
            var box = Enumerable.Range(0, 9).Select(k => g[(i / 3 * 3 + k / 3) * 9 + i % 3 * 3 + k % 3]);
            if (row.Distinct().Count() != 9 || col.Distinct().Count() != 9 || box.Distinct().Count() != 9) return false;
        }
        return cages.All(cg => cg.Cells.Sum(c => g[c]) == cg.Sum && cg.Cells.Select(c => g[c]).Distinct().Count() == cg.Cells.Length);
    }
}
