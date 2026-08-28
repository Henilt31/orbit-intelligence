using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Orbit.Core.Intelligence;

public static class OrbitMathSolver
{
    public static bool CanSolve(string text)
    {
        var expr = ExtractExpression(text);
        return expr is not null && TryEvaluate(expr, out _);
    }

    public static bool TrySolve(string text, out string answer)
    {
        answer = "";
        var expr = ExtractExpression(text);
        if (expr is null || !TryEvaluate(expr, out var value)) return false;

        var display = FormatExpression(expr);
        answer = $"{display} = {FormatNumber(value)}";
        return true;
    }

    private static string? ExtractExpression(string raw)
    {
        var t = (raw ?? "").Trim();
        if (t.Length < 2) return null;

        var m = Regex.Match(t,
            @"^(?:what('?s| is)|calculate|compute|solve|evaluate|work out)\s+(?<e>.+?)\s*$",
            RegexOptions.IgnoreCase);
        if (m.Success) t = m.Groups["e"].Value.Trim();

        t = NormalizeWords(t);
        t = Regex.Replace(t, @"\s+", "");

        if (!Regex.IsMatch(t, @"\d")) return null;
        if (!Regex.IsMatch(t, @"^[\d+\-*/().,%^eE]+$")) return null;

        return t;
    }

    private static string NormalizeWords(string text)
    {
        var t = text;
        t = Regex.Replace(t, @"\btimes\b", "*", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bmultiplied\s+by\b", "*", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bplus\b", "+", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bminus\b", "-", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bsubtract\b", "-", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bdivided\s+by\b", "/", RegexOptions.IgnoreCase);
        t = Regex.Replace(t, @"\bover\b", "/", RegexOptions.IgnoreCase);
        t = t.Replace('×', '*').Replace('÷', '/').Replace("**", "^");
        return t;
    }

    private static string FormatExpression(string expr)
    {
        var t = expr;
        t = t.Replace("+", " + ").Replace("-", " - ").Replace("*", " × ").Replace("/", " ÷ ").Replace("^", " ^ ");
        return Regex.Replace(t, @"\s+", " ").Trim();
    }

    private static bool TryEvaluate(string expr, out double result)
    {
        result = 0;
        try
        {
            var prepared = Preprocess(expr);
            if (string.IsNullOrWhiteSpace(prepared)) return false;
            var obj = new DataTable().Compute(prepared, null);
            if (obj is null) return false;
            result = Convert.ToDouble(obj, CultureInfo.InvariantCulture);
            if (double.IsNaN(result) || double.IsInfinity(result)) return false;
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string Preprocess(string expr)
    {
        var e = expr.Trim();
        if (e.Length == 0) return "";

        e = Regex.Replace(e, @"(\d+(?:\.\d+)?)\s*\^\s*(\d+(?:\.\d+)?)", m =>
        {
            var a = double.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var b = double.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            return Math.Pow(a, b).ToString(CultureInfo.InvariantCulture);
        });

        e = Regex.Replace(e, @"sqrt\(([^)]+)\)", m =>
        {
            if (!TryEvaluate(m.Groups[1].Value, out var v)) throw new InvalidOperationException();
            return Math.Sqrt(v).ToString(CultureInfo.InvariantCulture);
        }, RegexOptions.IgnoreCase);

        e = e.Replace("%", "/100");
        return e;
    }

    private static string FormatNumber(double value)
    {
        if (Math.Abs(value % 1) < 1e-9)
            return ((long)Math.Round(value)).ToString(CultureInfo.InvariantCulture);
        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
