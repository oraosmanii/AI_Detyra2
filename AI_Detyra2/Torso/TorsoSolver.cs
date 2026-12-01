using System.Diagnostics;
using System.Text;

namespace AI_Detyra2.Torso;

public sealed class TorsoProblem
{
    public int N { get; }
    public int[][] Adj { get; }

    public TorsoProblem(int n, int[][] adj) { N = n; Adj = adj; }

    public static TorsoProblem Load(string path) => FromLines(File.ReadLines(path));

    public static TorsoProblem Example() =>
        FromLines(new[] { "0 1", "0 2", "1 6", "2 8", "3 8", "3 9", "4 5", "4 6", "4 7" });

    public static TorsoProblem FromLines(IEnumerable<string> lines)
    {
        var edges = lines
            .Select(l => l.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .Where(p => p.Length >= 2)
            .Select(p => (int.Parse(p[0]), int.Parse(p[1]))).ToList();
        int n = edges.Max(e => Math.Max(e.Item1, e.Item2)) + 1;
        var sets = Enumerable.Range(0, n).Select(_ => new HashSet<int>()).ToArray();
        foreach (var (u, v) in edges)
            if (u != v) { sets[u].Add(v); sets[v].Add(u); }
        return new TorsoProblem(n, sets.Select(s => s.ToArray()).ToArray());
    }

    public int[] OutDegrees(int[] perm)
    {
        var pos = new int[N];
        for (int i = 0; i < N; i++) pos[perm[i]] = i;
        var adj = Adj.Select(a => new HashSet<int>(a)).ToArray();

        var deg = new int[N];
        for (int i = 0; i < N; i++)
        {
            var outs = adj[perm[i]].Where(v => pos[v] > i).ToList();
            deg[i] = outs.Count;
            foreach (int a in outs)
                foreach (int b in outs)
                    if (a != b) adj[a].Add(b);
        }
        return deg;
    }

    public int Width(int[] perm, int t) => OutDegrees(perm).Skip(t).Max();

    public int Cost(int[] perm, int t)
    {
        var torso = OutDegrees(perm).Skip(t).ToArray();
        int width = torso.Max();
        return width * N + torso.Count(d => d == width);
    }

    public static int[] MinDegreeOrder(TorsoProblem p)
    {
        var adj = p.Adj.Select(a => new HashSet<int>(a)).ToArray();
        var removed = new bool[p.N];
        var order = new List<int>();
        var queue = new PriorityQueue<int, int>();
        for (int v = 0; v < p.N; v++) queue.Enqueue(v, adj[v].Count);

        while (queue.TryDequeue(out int v, out int degree))
        {
            if (removed[v] || degree != adj[v].Count) continue;
            removed[v] = true;
            order.Add(v);
            foreach (int a in adj[v])
            {
                adj[a].Remove(v);
                foreach (int b in adj[v]) if (a != b) adj[a].Add(b);
                queue.Enqueue(a, adj[a].Count);
            }
        }
        return order.ToArray();
    }
}

public sealed class TorsoAnnealer
{
    private readonly TorsoProblem _p;
    private readonly Random _rnd;

    public long Iterations { get; private set; }

    public TorsoAnnealer(TorsoProblem p, int seed) { _p = p; _rnd = new Random(seed); }

    public (int[] perm, int width) Run(int[] start, int t, TimeSpan budget, double t0 = 2, double tEnd = 0.05)
    {
        var sw = Stopwatch.StartNew();
        var current = (int[])start.Clone();
        int cost = _p.Cost(current, t);
        var best = ((int[])current.Clone(), cost);

        while (sw.Elapsed < budget)
        {
            double temp = t0 * Math.Pow(tEnd / t0, sw.Elapsed / budget);

            int i = _rnd.Next(t, _p.N), j = _rnd.Next(_p.N);
            (current[i], current[j]) = (current[j], current[i]);
            int candCost = _p.Cost(current, t);
            Iterations++;

            int delta = candCost - cost;
            if (delta <= 0 || _rnd.NextDouble() < Math.Exp(-delta / temp))
            {
                cost = candCost;
                if (cost < best.Item2) best = ((int[])current.Clone(), cost);
            }
            else
            {
                (current[i], current[j]) = (current[j], current[i]);
            }
        }
        return (best.Item1, _p.Width(best.Item1, t));
    }

    public static string SubmissionJson(string problemId, IEnumerable<(int[] perm, int t)> solutions)
    {
        var vectors = solutions.Select(s => "[" + string.Join(",", s.perm) + "," + s.t + "]");
        var sb = new StringBuilder();
        sb.AppendLine("[");
        sb.AppendLine("  {");
        sb.AppendLine($"    \"decisionVector\": [{string.Join(",", vectors)}],");
        sb.AppendLine($"    \"problem\": \"{problemId}\",");
        sb.AppendLine("    \"challenge\": \"spoc-3-torso-decompositions\"");
        sb.AppendLine("  }");
        sb.AppendLine("]");
        return sb.ToString();
    }
}
