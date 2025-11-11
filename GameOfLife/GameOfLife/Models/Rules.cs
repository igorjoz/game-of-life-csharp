using System;
using System.Collections.Generic;
using System.Linq;

namespace GameOfLife.Models;

public class Rules
{
    public HashSet<int> Birth { get; } = new();
    public HashSet<int> Survival { get; } = new();

    public static Rules Parse(string text)
    {
        // Accept formats like B3/S23 or b3/s23 or S23/B3 (order flexible)
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Rules text empty");
        text = text.Trim();
        var parts = text.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var rules = new Rules();
        foreach (var p in parts)
        {
            var up = p.ToUpperInvariant();
            if (up.StartsWith("B"))
            {
                rules.Birth.Clear();
                foreach (char c in up.Skip(1)) if (char.IsDigit(c)) rules.Birth.Add(c - '0');
            }
            else if (up.StartsWith("S"))
            {
                rules.Survival.Clear();
                foreach (char c in up.Skip(1)) if (char.IsDigit(c)) rules.Survival.Add(c - '0');
            }
        }
        if (rules.Birth.Count == 0 && rules.Survival.Count == 0)
            throw new FormatException("Invalid rules format. Expected B../S..");
        return rules;
    }

    public override string ToString()
    {
        string b = string.Concat(Birth.OrderBy(x => x));
        string s = string.Concat(Survival.OrderBy(x => x));
        return $"B{b}/S{s}";
    }
}
