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
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Rules text empty");
        text = text.Trim();
        var parts = text.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var rules = new Rules();
        bool foundB = false, foundS = false;
        
        foreach (var p in parts)
        {
            var up = p.ToUpperInvariant();
            if (up.StartsWith("B"))
            {
                foundB = true;
                rules.Birth.Clear();
                var rest = up.Substring(1);
                if (!string.IsNullOrEmpty(rest) && rest != "?")
                {
                    foreach (char c in rest)
                    {
                        if (char.IsDigit(c))
                        {
                            int digit = c - '0';
                            if (digit >= 0 && digit <= 8)
                                rules.Birth.Add(digit);
                        }
                    }
                }
            }
            else if (up.StartsWith("S"))
            {
                foundS = true;
                rules.Survival.Clear();
                var rest = up.Substring(1);
                if (!string.IsNullOrEmpty(rest) && rest != "?")
                {
                    foreach (char c in rest)
                    {
                        if (char.IsDigit(c))
                        {
                            int digit = c - '0';
                            if (digit >= 0 && digit <= 8)
                                rules.Survival.Add(digit);
                        }
                    }
                }
            }
        }
        
        if (!foundB && !foundS)
            throw new FormatException("Invalid rules format. Expected B../S..");
        
        return rules;
    }

    public override string ToString()
    {
        string b = Birth.Count > 0 ? string.Concat(Birth.OrderBy(x => x)) : "";
        string s = Survival.Count > 0 ? string.Concat(Survival.OrderBy(x => x)) : "";
        return $"B{b}/S{s}";
    }
}
