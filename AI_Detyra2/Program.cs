using System.Text;
using AI_Detyra2.BlockedQueens;
using AI_Detyra2.KillerSudoku;
using AI_Detyra2.Seating;
using AI_Detyra2.Torso;

namespace AI_Detyra2;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0)
        {
            Run(args[0].ToLowerInvariant(), args.Skip(1).ToArray());
            return;
        }

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== Detyra 2 — Kërkimi i informuar, SAT, CSP, Local Search ===");
            Console.WriteLine("1. Blocked N-Queens (A*)");
            Console.WriteLine("2. Ulja e mysafirëve (formula SAT)");
            Console.WriteLine("3. Killer Sudoku (CSP)");
            Console.WriteLine("4. Torso Decompositions (Simulated Annealing)");
            Console.WriteLine("0. Dalje");
            Console.Write("Zgjedhja: ");
            switch (Console.ReadLine()?.Trim())
            {
                case "1": RunQueens(); break;
                case "2": RunSat(); break;
                case "3": RunKiller(); break;
                case "4": RunTorso("easy", 120); break;
                case "0":
                case null:
                    return;
            }
        }
    }

    private static void Run(string command, string[] rest)
    {
        switch (command)
        {
            case "queens": RunQueens(); break;
            case "sat": RunSat(); break;
            case "killer": RunKiller(); break;
            case "torso":
                RunTorso(rest.Length > 0 ? rest[0] : "easy", rest.Length > 1 ? int.Parse(rest[1]) : 120);
                break;
            case "all":
                RunQueens(); RunSat(); RunKiller(); RunTorso("easy", 120);
                break;
            default:
                Console.WriteLine($"Komandë e panjohur: {command}");
                break;
        }
    }

    private static void RunSat()
    {
        Header("2. ULJA E MYSAFIRËVE — formula SAT");
        Console.WriteLine($"{SeatingFormula.Guests} mysafirë (M1..M{SeatingFormula.Guests}, tek = mashkull, çift = femër), " +
                          $"{SeatingFormula.Tables} tavolina × {SeatingFormula.Seats} karrige");
        Console.WriteLine("Nuk ulen bashkë: " + string.Join(", ", SeatingFormula.Apart.Select(p => $"(M{p.a}, M{p.b})")));
        Console.WriteLine("Ulen bashkë:     " + string.Join(", ", SeatingFormula.Together.Select(p => $"(M{p.a}, M{p.b})")));

        PrintRule("(1) Çdo mysafir të paktën në një tavolinë", SeatingFormula.AtLeastOneTable());
        PrintRule("(2) Çdo mysafir të shumtën në një tavolinë", SeatingFormula.AtMostOneTable());
        PrintRule("(4) Çiftet që nuk ulen bashkë", SeatingFormula.NotTogether());
        PrintRule("(5) Çiftet që ulen bashkë", SeatingFormula.MustBeTogether());

        var men = Enumerable.Range(1, SeatingFormula.Guests).Where(SeatingFormula.IsMale).ToList();
        int women = SeatingFormula.Guests - men.Count;
        var groupsOf11 = SeatingFormula.Binomial(SeatingFormula.Guests, SeatingFormula.Seats + 1) * SeatingFormula.Tables;
        var groupsOf7 = (SeatingFormula.Binomial(men.Count, SeatingFormula.MaxPerGender + 1)
                         + SeatingFormula.Binomial(women, SeatingFormula.MaxPerGender + 1)) * SeatingFormula.Tables;

        Console.WriteLine($"\n(3) Të shumtën {SeatingFormula.Seats} për tavolinë — {groupsOf11:N0} klauzola (shumë për t'u gjeneruar). Shembull:");
        Console.WriteLine("    " + SeatingFormula.GroupExample(Enumerable.Range(1, SeatingFormula.Seats + 1), 1));
        Console.WriteLine($"\n(6) Të shumtën {SeatingFormula.MaxPerGender} meshkuj / femra për tavolinë — {groupsOf7:N0} klauzola. Shembull:");
        Console.WriteLine("    " + SeatingFormula.GroupExample(men.Take(SeatingFormula.MaxPerGender + 1), 1));
    }

    private static void PrintRule(string title, List<string> clauses)
    {
        Console.WriteLine($"\n{title} — {clauses.Count:N0} klauzola, p.sh.:");
        foreach (var c in clauses.Take(2)) Console.WriteLine("    " + c);
    }

    private static void Header(string title)
    {
        Console.WriteLine();
        Console.WriteLine(new string('=', 70));
        Console.WriteLine(title);
        Console.WriteLine(new string('=', 70));
    }

    private static void RunQueens()
    {
        Header("1. BLOCKED N-QUEENS — A* me katër heuristika");
        var instances = new (int n, int seed)[] { (8, 1), (12, 2), (16, 3), (20, 4), (30, 5) };
        const int blockedPercent = 15;
        const long limit = 100_000;

        Console.WriteLine($"Instancat: N×N me ~{blockedPercent}% qeliza të bllokuara (seed fiks). Kufiri: {limit:N0} nyje.\n");
        Console.WriteLine($"{"N",3} | {"Heuristika",-20} | {"Nyje të zgjeruara",18} | {"Të gjeneruara",14} | {"Koha (ms)",10} | Rezultati");
        Console.WriteLine(new string('-', 92));

        foreach (var (n, seed) in instances)
        {
            var board = BlockedQueensSolver.RandomBoard(n, blockedPercent, seed);
            int[]? shown = null;
            foreach (Heuristic h in Enum.GetValues<Heuristic>())
            {
                var solver = new BlockedQueensSolver(n, board);
                var sol = solver.Solve(h, limit);
                string res = sol != null ? (BlockedQueensSolver.IsValid(n, board, sol) ? "zgjidhje e saktë" : "GABIM")
                           : solver.LimitReached ? "kufiri u arrit" : "nuk ka zgjidhje";
                Console.WriteLine($"{n,3} | {h,-20} | {solver.NodesExpanded,18:N0} | {solver.NodesGenerated,14:N0} | {solver.Elapsed.TotalMilliseconds,10:N1} | {res}");
                shown ??= sol;
            }
            if (n == 8)
            {
                Console.WriteLine("\nTabela 8×8 (# = e bllokuar, Q = mbretëresha):");
                Console.WriteLine(BlockedQueensSolver.Format(n, board, shown));
            }
            Console.WriteLine(new string('-', 92));
        }
    }

    private static void RunKiller()
    {
        Header("3. KILLER SUDOKU — CSP (backtracking + MRV + forward checking + konsistencë kafazesh)");
        var cages = KillerSudokuSolver.Parse(KillerPuzzle.Layout, KillerPuzzle.Sums);
        Console.WriteLine($"Kafaze: {cages.Length}. Rregulli (çdo shkronjë = një kafaz):");
        foreach (var row in KillerPuzzle.Layout) Console.WriteLine("  " + string.Join(' ', row.ToCharArray()));
        Console.WriteLine("Shumat: " + string.Join(", ", KillerPuzzle.Sums.Select(kv => $"{kv.Key}={kv.Value}")));

        var solver = new KillerSudokuSolver(cages);
        var sol = solver.Solve(maxSolutions: 2);
        if (sol == null) { Console.WriteLine("Nuk ka zgjidhje."); return; }

        Console.WriteLine("\nZgjidhja:");
        Console.WriteLine(KillerSudokuSolver.Format(sol));
        Console.WriteLine($"Nyje: {solver.Nodes:N0}, kthime prapa: {solver.Backtracks:N0}, koha: {solver.Elapsed.TotalMilliseconds:N1} ms");
        Console.WriteLine($"E vlefshme: {KillerSudokuSolver.IsValid(cages, sol)}, " +
                          $"zgjidhja është {(solver.SolutionsFound == 1 ? "unike" : "jo unike")}");
    }

    private static void RunTorso(string level, int seconds)
    {
        Header($"4. TORSO DECOMPOSITIONS ({level}) — Simulated Annealing, {seconds}s");
        var ex = TorsoProblem.Example();
        int exWidth = ex.Width(new[] { 0, 1, 2, 4, 5, 3, 6, 8, 9, 7 }, 6);
        Console.WriteLine($"Kontroll me shembullin zyrtar (t = 6): size = 4, width = {exWidth} (pritet 2)");
        string path = Path.Combine(AppContext.BaseDirectory, "Torso", "data", $"{level}.gr");
        var problem = TorsoProblem.Load(path);
        Console.WriteLine($"Grafi: n = {problem.N}, m = {problem.Adj.Sum(a => a.Length) / 2}");

        var start = TorsoProblem.MinDegreeOrder(problem);
        int[] sizes = { problem.N, 300, 200, 150, 100, 75, 50, 25, 10 };
        var budget = TimeSpan.FromSeconds((double)seconds / sizes.Length);
        var sa = new TorsoAnnealer(problem, seed: 42);
        var solutions = new List<(int[] perm, int t)>();

        foreach (int size in sizes)
        {
            int t = problem.N - size;
            solutions.Add((sa.Run(start, t, budget).perm, t));
        }

        Console.WriteLine($"\n{"size",6} | {"t",5} | {"width (min-degree)",18} | {"width (SA)",10}");
        for (int k = 0; k < sizes.Length; k++)
        {
            int t = solutions[k].t;
            var best = solutions.Select(s => s.perm).MinBy(p => problem.Width(p, t))!;
            solutions[k] = (best, t);
            Console.WriteLine($"{sizes[k],6} | {t,5} | {problem.Width(start, t),18} | {problem.Width(best, t),10}");
        }
        Console.WriteLine($"Iteracione SA gjithsej: {sa.Iterations:N0}");

        string outPath = Path.Combine(AppContext.BaseDirectory, $"torso_{level}_submission.json");
        string problemId = level switch { "easy" => "small-graph", "medium" => "medium-graph", _ => "large-graph" };
        File.WriteAllText(outPath, TorsoAnnealer.SubmissionJson(problemId, solutions));
        Console.WriteLine($"\nSkedari i dorëzimit: {outPath}");
    }
}
