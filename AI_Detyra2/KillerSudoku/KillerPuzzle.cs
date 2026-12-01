namespace AI_Detyra2.KillerSudoku;

public static class KillerPuzzle
{
    public static readonly string[] Layout =
    {
        "rrcbbtCii",
        "rccbbtthw",
        "kkkpppzhw",
        "xxeemBzhw",
        "fffemBjdd",
        "uufFFjjod",
        "uEsssvvgG",
        "HAAaaqqgg",
        "yyDllllnn",
    };

    public static readonly Dictionary<char, int> Sums = new()
    {
        ['a'] = 5, ['b'] = 23, ['c'] = 13, ['d'] = 16, ['e'] = 24, ['f'] = 15, ['g'] = 16, ['h'] = 12, ['i'] = 3,
        ['j'] = 19, ['k'] = 18, ['l'] = 17, ['m'] = 11, ['n'] = 16, ['o'] = 5, ['p'] = 9, ['q'] = 15, ['r'] = 14,
        ['s'] = 9, ['t'] = 16, ['u'] = 17, ['v'] = 9, ['w'] = 18, ['x'] = 13, ['y'] = 7, ['z'] = 9, ['A'] = 15,
        ['B'] = 4, ['C'] = 9, ['D'] = 5, ['E'] = 6, ['F'] = 11, ['G'] = 4, ['H'] = 2,
    };
}
