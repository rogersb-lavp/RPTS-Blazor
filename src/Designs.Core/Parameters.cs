using System.Globalization;
using System.Text.RegularExpressions;

namespace Designs.Core;

/// <summary>
/// A named number on a design, e.g. V_in = 12 V, or a formula over other parameters, e.g.
/// P_total = V_in * I_load. Requirements can be checked against it, so changing one value
/// re-checks every requirement that depends on it.
/// </summary>
public sealed class Parameter
{
    public int Id { get; set; }
    /// <summary>Letters, digits and underscores, starting with a letter: V_in, I_load, Mass2.</summary>
    public string Name { get; set; } = "";
    /// <summary>A number (SI prefixes allowed: 3.3, 500m, 4.7k) or a formula starting with "=".</summary>
    public string Expr { get; set; } = "";
    public string Unit { get; set; } = "";
    public string Note { get; set; } = "";
}

public enum CheckOp { AtMost, AtLeast, Below, Above, Equal, Between }

/// <summary>A requirement's automatic check: a parameter compared with a limit (or a range).</summary>
public sealed class ReqCheck
{
    public string Param { get; set; } = "";
    public CheckOp Op { get; set; } = CheckOp.AtMost;
    public string Limit { get; set; } = "";
    /// <summary>The top of the range, for Between.</summary>
    public string Limit2 { get; set; } = "";
    /// <summary>Allowed error for Equal, as a percentage of the limit.</summary>
    public double TolerancePct { get; set; } = 1;
}

public enum CheckState { NotSet, Pass, Fail, NoValue }

public sealed record CheckResult(CheckState State, double? Value, string Text);

public sealed record ParamValue(double? Value, string? Error);

public static partial class Parameters
{
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*$")] private static partial Regex NameRule();

    public static bool ValidName(string n) => NameRule().IsMatch(n ?? "") && !Builtins.Contains(n, StringComparer.OrdinalIgnoreCase) && !Functions.ContainsKey(n.ToLowerInvariant());

    /// <summary>Numbers the design gives without anyone typing them.</summary>
    public static readonly string[] Builtins = ["bom_cost", "bom_lines", "bom_parts", "build_qty", "budget", "spent", "pi"];

    private static readonly Dictionary<string, Func<double[], double>> Functions = new()
    {
        ["min"] = a => a.Min(), ["max"] = a => a.Max(), ["abs"] = a => Math.Abs(a[0]), ["sqrt"] = a => Math.Sqrt(a[0]),
        ["round"] = a => a.Length > 1 ? Math.Round(a[0], (int)a[1]) : Math.Round(a[0]), ["sum"] = a => a.Sum(),
        ["log10"] = a => Math.Log10(a[0]), ["ln"] = a => Math.Log(a[0]), ["exp"] = a => Math.Exp(a[0]),
    };

    /// <summary>Works out every parameter's value. Bad formulas and loops give an error for that parameter only.</summary>
    public static Dictionary<string, ParamValue> Evaluate(Design d, IReadOnlyDictionary<int, Part>? parts = null)
    {
        var byName = new Dictionary<string, Parameter>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in d.Parameters) byName.TryAdd(p.Name.Trim(), p);
        var done = new Dictionary<string, ParamValue>(StringComparer.OrdinalIgnoreCase);
        var busy = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        double BuiltIn(string n) => n.ToLowerInvariant() switch
        {
            "bom_cost" => (double)Bom.Rows(d, parts ?? new Dictionary<int, Part>()).Sum(r => r.Extended),
            "bom_lines" => d.Bom.Count,
            "bom_parts" => d.Bom.Sum(b => b.Qty),
            "build_qty" => d.BuildQty,
            "budget" => (double)d.Budget,
            "spent" => (double)d.Spent,
            "pi" => Math.PI,
            _ => double.NaN,
        };

        ParamValue Get(string name)
        {
            if (done.TryGetValue(name, out var v)) return v;
            if (!byName.TryGetValue(name, out var p))
            {
                if (Builtins.Contains(name, StringComparer.OrdinalIgnoreCase)) return new(BuiltIn(name), null);
                return new(null, $"No parameter called {name}");
            }
            if (!busy.Add(name)) return new(null, $"{name} depends on itself");
            ParamValue r;
            try
            {
                var e = p.Expr.Trim();
                if (e.Length == 0) r = new(null, null);
                else if (e.StartsWith('='))
                {
                    var val = new Parser(e[1..], n => Get(n) is { Value: { } x } ? x : throw new FormatException(Get(n).Error ?? $"{n} has no value")).Run();
                    r = double.IsFinite(val) ? new(val, null) : new(null, "The result isn't a number");
                }
                else r = ParseNumber(e) is { } n ? new(n, null) : new(null, $"\"{e}\" isn't a number (start a formula with =)");
            }
            catch (FormatException ex) { r = new(null, ex.Message); }
            busy.Remove(name);
            done[name] = r;
            return r;
        }

        foreach (var n in byName.Keys) Get(n);
        foreach (var b in Builtins) done.TryAdd(b, new(BuiltIn(b), null));
        return done;
    }

    /// <summary>A number with an optional SI prefix and unit: 3.3, 3.3V, 500m, 4k7, 2.2µ, 1e-3.</summary>
    public static double? ParseNumber(string text)
    {
        var t = (text ?? "").Trim().Replace(",", "").Replace(" ", "");
        if (t.Length == 0) return null;
        if (double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out var plain)) return plain;
        var m = Regex.Match(t, @"^([-+]?\d*\.?\d+(?:[eE][-+]?\d+)?)([pnuµmkKMG])?(\d*)([A-Za-zΩ°%]*)$");
        if (!m.Success) return null;
        var num = m.Groups[1].Value + (m.Groups[3].Value.Length > 0 ? "." + m.Groups[3].Value : "");
        if (m.Groups[3].Value.Length > 0 && m.Groups[1].Value.Contains('.')) return null;
        if (!double.TryParse(num, NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) return null;
        var mult = m.Groups[2].Value switch
        {
            "p" => 1e-12, "n" => 1e-9, "u" or "µ" => 1e-6, "m" => 1e-3, "k" or "K" => 1e3, "M" => 1e6, "G" => 1e9, _ => 1,
        };
        // An "m" right after the number is milli ("5m" and "5mA" are 0.005); write units in the Unit column.
        return v * mult;
    }

    public static string Format(double? v, string unit = "")
    {
        if (v is not { } x) return "—";
        var s = Math.Abs(x) is >= 1e6 or (< 1e-3 and > 0) ? x.ToString("0.###e0", CultureInfo.InvariantCulture) : x.ToString("0.####", CultureInfo.InvariantCulture);
        return unit.Length > 0 ? $"{s} {unit}" : s;
    }

    public static string Symbol(CheckOp op) => op switch
    {
        CheckOp.AtMost => "≤", CheckOp.AtLeast => "≥", CheckOp.Below => "<", CheckOp.Above => ">", CheckOp.Equal => "=", _ => "between",
    };

    /// <summary>Checks one requirement against the parameter values.</summary>
    public static CheckResult Check(ReqCheck? c, IReadOnlyDictionary<string, ParamValue> values, Design d)
    {
        if (c is null || string.IsNullOrWhiteSpace(c.Param)) return new(CheckState.NotSet, null, "");
        var unit = d.Parameters.FirstOrDefault(p => p.Name.Equals(c.Param.Trim(), StringComparison.OrdinalIgnoreCase))?.Unit ?? "";
        values.TryGetValue(c.Param.Trim(), out var pv);
        if (pv?.Value is not { } v) return new(CheckState.NoValue, null, pv?.Error ?? $"{c.Param} has no value yet");
        var a = ParseNumber(c.Limit);
        if (a is null) return new(CheckState.NoValue, v, "The limit isn't a number");
        var b = ParseNumber(c.Limit2);
        if (c.Op == CheckOp.Between && b is null) return new(CheckState.NoValue, v, "Give the top of the range");
        var ok = c.Op switch
        {
            CheckOp.AtMost => v <= a,
            CheckOp.AtLeast => v >= a,
            CheckOp.Below => v < a,
            CheckOp.Above => v > a,
            CheckOp.Equal => Math.Abs(v - a.Value) <= Math.Abs(a.Value) * c.TolerancePct / 100 + 1e-12,
            _ => v >= Math.Min(a.Value, b!.Value) && v <= Math.Max(a.Value, b.Value),
        };
        var want = c.Op == CheckOp.Between ? $"{Format(a)}–{Format(b)}" : $"{Symbol(c.Op)} {Format(a)}{(c.Op == CheckOp.Equal ? $" ±{c.TolerancePct:0.##}%" : "")}";
        return new(ok ? CheckState.Pass : CheckState.Fail, v, $"{c.Param} = {Format(v, unit)}, needs {want}{(unit.Length > 0 ? " " + unit : "")}");
    }

    /// <summary>Requirements whose check uses this parameter, directly or through formulas.</summary>
    public static IEnumerable<Requirement> UsedBy(Design d, string name)
    {
        var users = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { name };
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (var p in d.Parameters.Where(p => p.Expr.TrimStart().StartsWith('=') && !users.Contains(p.Name)))
                if (Words(p.Expr).Any(users.Contains)) grew |= users.Add(p.Name);
        }
        return d.Requirements.Where(r => r.Check is { } c && users.Contains(c.Param.Trim()));
    }

    private static IEnumerable<string> Words(string expr) => Regex.Matches(expr, @"[A-Za-z][A-Za-z0-9_]*").Select(m => m.Value);

    /// <summary>A small arithmetic parser: + - * / ^, brackets, numbers with SI prefixes, names, and a few functions.</summary>
    private sealed class Parser(string text, Func<string, double> lookup)
    {
        private int i;

        public double Run()
        {
            var v = Sum();
            Skip();
            if (i < text.Length) throw new FormatException($"Unexpected \"{text[i]}\" in the formula");
            return v;
        }

        private void Skip() { while (i < text.Length && char.IsWhiteSpace(text[i])) i++; }
        private bool Eat(char c) { Skip(); if (i < text.Length && text[i] == c) { i++; return true; } return false; }

        private double Sum()
        {
            var v = Product();
            while (true)
            {
                if (Eat('+')) v += Product();
                else if (Eat('-')) v -= Product();
                else return v;
            }
        }

        private double Product()
        {
            var v = Power();
            while (true)
            {
                if (Eat('*')) v *= Power();
                else if (Eat('/')) { var d = Power(); if (d == 0) throw new FormatException("Divides by zero"); v /= d; }
                else return v;
            }
        }

        private double Power()
        {
            var v = Unary();
            return Eat('^') ? Math.Pow(v, Power()) : v;
        }

        private double Unary() => Eat('-') ? -Unary() : Eat('+') ? Unary() : Atom();

        private double Atom()
        {
            Skip();
            if (i >= text.Length) throw new FormatException("The formula ends too soon");
            if (Eat('('))
            {
                var v = Sum();
                if (!Eat(')')) throw new FormatException("A bracket isn't closed");
                return v;
            }
            var c = text[i];
            if (char.IsDigit(c) || c == '.')
            {
                var s = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] is '.' or 'µ' ||
                       ((text[i] is '-' or '+') && i > s && text[i - 1] is 'e' or 'E' && char.IsDigit(text[s])))) i++;
                var token = text[s..i];
                return ParseNumber(token) ?? throw new FormatException($"\"{token}\" isn't a number");
            }
            if (char.IsLetter(c))
            {
                var s = i;
                while (i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_')) i++;
                var name = text[s..i];
                if (Eat('('))
                {
                    if (!Functions.TryGetValue(name.ToLowerInvariant(), out var f)) throw new FormatException($"There's no function called {name}");
                    var args = new List<double>();
                    if (!Eat(')'))
                    {
                        do args.Add(Sum()); while (Eat(','));
                        if (!Eat(')')) throw new FormatException($"{name}( isn't closed");
                    }
                    if (args.Count == 0) throw new FormatException($"{name}() needs a value");
                    return f([.. args]);
                }
                return lookup(name);
            }
            throw new FormatException($"Unexpected \"{c}\" in the formula");
        }
    }
}
