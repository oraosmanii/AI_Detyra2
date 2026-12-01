using System.Numerics;

namespace AI_Detyra2.Seating;

public static class SeatingFormula
{
    public const int Guests = 100, Tables = 10, Seats = 10, MaxPerGender = 6;

    public static readonly (int a, int b)[] Apart = { (1, 5), (2, 8), (3, 9), (10, 20), (15, 30) };
    public static readonly (int a, int b)[] Together = { (4, 6), (7, 11), (12, 13) };

    public static bool IsMale(int g) => g % 2 == 1;

    private static string X(int g, int t) => $"x(M{g},T{t})";
    private static string Not(string literal) => "¬" + literal;
    private static string Or(IEnumerable<string> literals) => "(" + string.Join(" ∨ ", literals) + ")";

    public static List<string> AtLeastOneTable()
    {
        var clauses = new List<string>();
        for (int g = 1; g <= Guests; g++)
            clauses.Add(Or(Enumerable.Range(1, Tables).Select(t => X(g, t))));
        return clauses;
    }

    public static List<string> AtMostOneTable()
    {
        var clauses = new List<string>();
        for (int g = 1; g <= Guests; g++)
            for (int t1 = 1; t1 <= Tables; t1++)
                for (int t2 = t1 + 1; t2 <= Tables; t2++)
                    clauses.Add(Or(new[] { Not(X(g, t1)), Not(X(g, t2)) }));
        return clauses;
    }

    public static List<string> NotTogether()
    {
        var clauses = new List<string>();
        foreach (var (a, b) in Apart)
            for (int t = 1; t <= Tables; t++)
                clauses.Add(Or(new[] { Not(X(a, t)), Not(X(b, t)) }));
        return clauses;
    }

    public static List<string> MustBeTogether()
    {
        var clauses = new List<string>();
        foreach (var (a, b) in Together)
            for (int t = 1; t <= Tables; t++)
            {
                clauses.Add(Or(new[] { Not(X(a, t)), X(b, t) }));
                clauses.Add(Or(new[] { X(a, t), Not(X(b, t)) }));
            }
        return clauses;
    }

    public static string GroupExample(IEnumerable<int> group, int t) => Or(group.Select(g => Not(X(g, t))));

    public static BigInteger Binomial(int n, int k)
    {
        BigInteger r = 1;
        for (int i = 1; i <= k; i++) r = r * (n - k + i) / i;
        return r;
    }
}
