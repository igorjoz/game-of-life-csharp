using System.Collections.Generic;

namespace GameOfLife.Models;

public class Pattern
{
    public string Name { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public bool[,] Grid { get; set; } = new bool[0, 0];
    public int Width => Grid.GetLength(1);
    public int Height => Grid.GetLength(0);

    public Pattern(string name, string category, bool[,] grid)
    {
        Name = name;
        Category = category;
        Grid = grid;
    }

    private static bool[,] ParsePattern(string pattern)
    {
        var lines = pattern.Split('\n', System.StringSplitOptions.RemoveEmptyEntries);
        if (lines.Length == 0) return new bool[0, 0];
        
        int rows = lines.Length;
        int cols = lines[0].Length;
        var grid = new bool[rows, cols];
        
        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols && c < lines[r].Length; c++)
            {
                grid[r, c] = lines[r][c] == 'O' || lines[r][c] == '1' || lines[r][c] == '#';
            }
        }
        return grid;
    }

    public static List<Pattern> GetBuiltInPatterns()
    {
        var patterns = new List<Pattern>();

        // ===== STILL LIFES (Statyczne) =====
        
        // Block
        patterns.Add(new Pattern("Block", "Still Lifes", ParsePattern(
            "OO\n" +
            "OO")));

        // Beehive
        patterns.Add(new Pattern("Beehive", "Still Lifes", ParsePattern(
            ".OO.\n" +
            "O..O\n" +
            ".OO.")));

        // Loaf
        patterns.Add(new Pattern("Loaf", "Still Lifes", ParsePattern(
            ".OO.\n" +
            "O..O\n" +
            ".O.O\n" +
            "..O.")));

        // Boat
        patterns.Add(new Pattern("Boat", "Still Lifes", ParsePattern(
            "OO.\n" +
            "O.O\n" +
            ".O.")));

        // Tub
        patterns.Add(new Pattern("Tub", "Still Lifes", ParsePattern(
            ".O.\n" +
            "O.O\n" +
            ".O.")));

        // ===== OSCILLATORS (Oscylatory) =====

        // Blinker (period 2)
        patterns.Add(new Pattern("Blinker", "Oscillators", ParsePattern(
            "OOO")));

        // Toad (period 2)
        patterns.Add(new Pattern("Toad", "Oscillators", ParsePattern(
            ".OOO\n" +
            "OOO.")));

        // Beacon (period 2)
        patterns.Add(new Pattern("Beacon", "Oscillators", ParsePattern(
            "OO..\n" +
            "OO..\n" +
            "..OO\n" +
            "..OO")));

        // Pulsar (period 3)
        patterns.Add(new Pattern("Pulsar", "Oscillators", ParsePattern(
            "..OOO...OOO..\n" +
            ".............\n" +
            "O....O.O....O\n" +
            "O....O.O....O\n" +
            "O....O.O....O\n" +
            "..OOO...OOO..\n" +
            ".............\n" +
            "..OOO...OOO..\n" +
            "O....O.O....O\n" +
            "O....O.O....O\n" +
            "O....O.O....O\n" +
            ".............\n" +
            "..OOO...OOO..")));

        // Pentadecathlon (period 15)
        patterns.Add(new Pattern("Pentadecathlon", "Oscillators", ParsePattern(
            "..O....O..\n" +
            "OO.OOOO.OO\n" +
            "..O....O..")));

        // ===== SPACESHIPS (Statki kosmiczne) =====

        // Glider
        patterns.Add(new Pattern("Glider", "Spaceships", ParsePattern(
            ".O.\n" +
            "..O\n" +
            "OOO")));

        // LWSS (Lightweight Spaceship)
        patterns.Add(new Pattern("LWSS", "Spaceships", ParsePattern(
            ".OOOO\n" +
            "O...O\n" +
            "....O\n" +
            "O..O.")));

        // MWSS (Middleweight Spaceship)
        patterns.Add(new Pattern("MWSS", "Spaceships", ParsePattern(
            "..O..\n" +
            "O...O\n" +
            ".....O\n" +
            "O....O\n" +
            ".OOOO.")));

        // HWSS (Heavyweight Spaceship)
        patterns.Add(new Pattern("HWSS", "Spaceships", ParsePattern(
            "..OO..\n" +
            "O....O\n" +
            "......O\n" +
            "O.....O\n" +
            ".OOOOO.")));

        // ===== METHUSELAHS (Metuzalemy) =====

        // R-pentomino
        patterns.Add(new Pattern("R-pentomino", "Methuselahs", ParsePattern(
            ".OO\n" +
            "OO.\n" +
            ".O.")));

        // Diehard
        patterns.Add(new Pattern("Diehard", "Methuselahs", ParsePattern(
            "......O.\n" +
            "OO......\n" +
            ".O...OOO")));

        // Acorn
        patterns.Add(new Pattern("Acorn", "Methuselahs", ParsePattern(
            ".O.....\n" +
            "...O...\n" +
            "OO..OOO")));

        // ===== GUNS (Działa) =====

        // Gosper Glider Gun
        patterns.Add(new Pattern("Gosper Glider Gun", "Guns", ParsePattern(
            "........................O...........\n" +
            "......................O.O...........\n" +
            "............OO......OO............OO\n" +
            "...........O...O....OO............OO\n" +
            "OO........O.....O...OO..............\n" +
            "OO........O...O.OO....O.O...........\n" +
            "..........O.....O.......O...........\n" +
            "...........O...O....................\n" +
            "............OO......................")));

        // ===== PUFFER TRAINS (Pociągi puffer) =====

        // Puffer train
        patterns.Add(new Pattern("Puffer Train", "Puffer Trains", ParsePattern(
            "...OOO\n" +
            "...O..\n" +
            "...O..\n" +
            "OOO...\n" +
            "..O...")));

        // ===== MISC PATTERNS =====

        // Eater
        patterns.Add(new Pattern("Eater", "Misc", ParsePattern(
            "OO..\n" +
            "O.O.\n" +
            "..O.\n" +
            "..OO")));

        // Glider Gun variant (simpler)
        patterns.Add(new Pattern("Simkin Glider Gun", "Guns", ParsePattern(
            "OO.....OO........................\n" +
            "OO.....OO........................\n" +
            ".................................\n" +
            "....OO...........................\n" +
            "....OO...........................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".........OO.OO...................\n" +
            ".........OO.OO...................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................................\n" +
            ".................OO.OO...........\n" +
            ".................OO.OO...........\n" +
            ".................................\n" +
            "...................OO............\n" +
            "...................O.O...........\n" +
            ".....................O...........\n" +
            "...................OO............\n" +
            ".................................\n" +
            ".....................OOO.........\n" +
            ".....................O...........\n" +
            "......................O..........")));

        // Galaxy
        patterns.Add(new Pattern("Galaxy", "Oscillators", ParsePattern(
            "OOOOOO.OO\n" +
            "OOOOOO.OO\n" +
            ".........\n" +
            "OO.OOOOOO\n" +
            "OO.OOOOOO\n" +
            "OO.OOOOOO\n" +
            ".........\n" +
            "OO.OOOOOO\n" +
            "OO.OOOOOO")));

        return patterns;
    }
}
