using GameOfLife.Models;
using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace GameOfLife.ViewModels;

public class MainViewModel : INotifyPropertyChanged
{
    private int _rows = 100;
    private int _columns = 100;
    private bool[,] _grid = new bool[100, 100];
    private readonly DispatcherTimer _timer;
    private int _stepIntervalMs = 100;
    private bool _isRunning;
    private string _rulesText = "B3/S23";
    private Rules _rules = Rules.Parse("B3/S23");
    private long _generation;
    private long _bornCount;
    private long _diedCount;
    private double _zoomLevel = 1.0;
    private string _cellShape = "Rectangle";
    private string _aliveColor = "LimeGreen";
    private string _deadColor = "#333";
    private Brush _aliveBrush;
    private Brush _deadBrush;
    private int _canvasRebuildTrigger = 0;

    public ObservableCollection<CellViewModel> Cells { get; } = new();

    public int Rows
    {
        get => _rows;
        set 
        { 
            if (_rows != value && value > 0 && value <= 1000) 
            { 
                _rows = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(CanvasHeight));
                // Automatically rebuild the grid when rows change
                BuildCells();
            } 
        }
    }

    public int Columns
    {
        get => _columns;
        set 
        { 
            if (_columns != value && value > 0 && value <= 1000) 
            { 
                _columns = value; 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(CanvasWidth));
                // Automatically rebuild the grid when columns change
                BuildCells();
            } 
        }
    }

    public double CanvasWidth => Columns * 10;
    public double CanvasHeight => Rows * 10;

    public int StepIntervalMs
    {
        get => _stepIntervalMs;
        set { if (_stepIntervalMs != value) { _stepIntervalMs = value; _timer.Interval = TimeSpan.FromMilliseconds(_stepIntervalMs); OnPropertyChanged(); } }
    }

    public bool IsRunning
    {
        get => _isRunning;
        set
        {
            if (_isRunning == value) return;
            _isRunning = value;
            OnPropertyChanged();
            if (_isRunning) _timer.Start(); else _timer.Stop();
            OnPropertyChanged(nameof(ModeText));
        }
    }

    public string ModeText => IsRunning ? "Running" : "Edit";

    public string RulesText
    {
        get => _rulesText;
        set { if (_rulesText != value) { _rulesText = value; OnPropertyChanged(); } }
    }

    public long Generation { get => _generation; private set { _generation = value; OnPropertyChanged(); } }
    public long BornCount { get => _bornCount; private set { _bornCount = value; OnPropertyChanged(); } }
    public long DiedCount { get => _diedCount; private set { _diedCount = value; OnPropertyChanged(); } }

    public double ZoomLevel
    {
        get => _zoomLevel;
        set 
        { 
            if (Math.Abs(_zoomLevel - value) > 0.001) 
            { 
                _zoomLevel = Math.Clamp(value, 0.1, 10.0); 
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(ZoomFactor)); 
                OnPropertyChanged(nameof(ZoomPercentage)); 
            } 
        }
    }

    public double ZoomFactor => ZoomLevel;
    public int ZoomPercentage => (int)(ZoomLevel * 100);

    public string CellShape
    {
        get => _cellShape;
        set { if (_cellShape != value) { _cellShape = value; OnPropertyChanged(); } }
    }

    public string AliveColor
    {
        get => _aliveColor;
        set 
        { 
            if (_aliveColor != value) 
            { 
                _aliveColor = value;
                var brush = (SolidColorBrush)(new BrushConverter().ConvertFromString(_aliveColor) ?? Brushes.LimeGreen);
                brush.Freeze(); // Freeze for better performance
                _aliveBrush = brush;
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(AliveBrush));
            } 
        }
    }

    public string DeadColor
    {
        get => _deadColor;
        set 
        { 
            if (_deadColor != value) 
            { 
                _deadColor = value;
                var brush = (SolidColorBrush)(new BrushConverter().ConvertFromString(_deadColor) ?? Brushes.DarkSlateGray);
                brush.Freeze(); // Freeze for better performance
                _deadBrush = brush;
                OnPropertyChanged(); 
                OnPropertyChanged(nameof(DeadBrush));
            } 
        }
    }

    public Brush AliveBrush => _aliveBrush;
    public Brush DeadBrush => _deadBrush;

    // This property is incremented to trigger canvas rebuild in the View
    public int CanvasRebuildTrigger 
    { 
        get => _canvasRebuildTrigger; 
        private set 
        { 
            _canvasRebuildTrigger = value; 
            OnPropertyChanged(); 
        } 
    }

    public ICommand ResizeCommand { get; }
    public ICommand ClearCommand { get; }
    public ICommand RandomizeCommand { get; }
    public ICommand StepCommand { get; }
    public ICommand ApplyRulesCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand LoadCommand { get; }
    public ICommand ZoomInCommand { get; }
    public ICommand ZoomOutCommand { get; }
    public ICommand ZoomResetCommand { get; }
    public ICommand ScreenshotCommand { get; }
    public ICommand PlacePatternCommand { get; }

    public MainViewModel()
    {
        // Initialize brushes and freeze them for better performance
        var aliveBrush = (SolidColorBrush)(new BrushConverter().ConvertFromString(_aliveColor) ?? Brushes.LimeGreen);
        aliveBrush.Freeze();
        _aliveBrush = aliveBrush;
        
        var deadBrush = (SolidColorBrush)(new BrushConverter().ConvertFromString(_deadColor) ?? Brushes.DarkSlateGray);
        deadBrush.Freeze();
        _deadBrush = deadBrush;
        
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(_stepIntervalMs) };
        _timer.Tick += (_, __) => Step();

        ResizeCommand = new DelegateCommand(Resize);
        ClearCommand = new DelegateCommand(Clear);
        RandomizeCommand = new DelegateCommand(Randomize);
        StepCommand = new DelegateCommand(() => { if (!IsRunning) Step(); });
        ApplyRulesCommand = new DelegateCommand(ApplyRules);
        SaveCommand = new DelegateCommand(SaveToFile);
        LoadCommand = new DelegateCommand(LoadFromFile);
        ZoomInCommand = new DelegateCommand(ZoomIn);
        ZoomOutCommand = new DelegateCommand(ZoomOut);
        ZoomResetCommand = new DelegateCommand(ZoomReset);
        ScreenshotCommand = new DelegateCommand(TakeScreenshot);
        PlacePatternCommand = new DelegateCommand(PlacePattern);

        BuildCells();
    }

    private void BuildCells()
    {
        Cells.Clear();
        _grid = new bool[Rows, Columns];
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
                Cells.Add(new CellViewModel(r, c, this));
        Generation = 0; BornCount = 0; DiedCount = 0;
        
        // Trigger canvas rebuild in the View
        CanvasRebuildTrigger++;
    }

    public void ToggleCell(CellViewModel cell)
    {
        if (IsRunning) return; // edit only when paused
        bool newVal = !cell.IsAlive;
        cell.IsAlive = newVal;
        _grid[cell.Row, cell.Col] = newVal;
    }

    private void Resize()
    {
        BuildCells();
    }

    private void Clear()
    {
        // Optimized: Directly set values without triggering individual property changes
        Array.Clear(_grid, 0, _grid.Length);
        for (int i = 0; i < Cells.Count; i++)
        {
            var cell = Cells[i];
            if (cell.IsAlive)
                cell.IsAlive = false;
        }
        Generation = 0; BornCount = 0; DiedCount = 0;
    }

    private void Randomize()
    {
        var rnd = new Random();
        long born = 0, died = 0;
        
        // Optimized: Batch updates to reduce UI overhead
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                bool val = rnd.NextDouble() < 0.3; // 30% alive
                int idx = r * Columns + c;
                var cell = Cells[idx];
                bool wasAlive = cell.IsAlive;
                
                if (wasAlive != val)
                {
                    if (val) born++; else died++;
                    cell.IsAlive = val;
                }
                _grid[r, c] = val;
            }
        }
        Generation = 0; BornCount = born; DiedCount = died;
    }

    private int CountNeighbors(int r, int c)
    {
        int count = 0;
        for (int dr = -1; dr <= 1; dr++)
        {
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int nr = r + dr;
                int nc = c + dc;
                if (nr >= 0 && nr < Rows && nc >= 0 && nc < Columns && _grid[nr, nc]) count++;
            }
        }
        return count;
    }

    private void Step()
    {
        var next = new bool[Rows, Columns];
        long born = 0, died = 0;
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                int n = CountNeighbors(r, c);
                bool alive = _grid[r, c];
                bool willLive = alive ? _rules.Survival.Contains(n) : _rules.Birth.Contains(n);
                next[r, c] = willLive;
                if (alive && !willLive) died++;
                if (!alive && willLive) born++;
            }
        }

        // Apply to grid and view models - optimized to only update changed cells
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                bool v = next[r, c];
                _grid[r, c] = v;
                int idx = r * Columns + c;
                var cell = Cells[idx];
                if (cell.IsAlive != v) 
                {
                    cell.IsAlive = v; // This will trigger PropertyChanged only if value changed
                }
            }
        }

        Generation++;
        BornCount += born;
        DiedCount += died;
    }

    private void ApplyRules()
    {
        try
        {
            _rules = Rules.Parse(RulesText);
            RulesText = _rules.ToString();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Invalid rules: {ex.Message}", "Rules", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void SaveToFile()
    {
        var dlg = new SaveFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*", FileName = "game_of_life.txt" };
        if (dlg.ShowDialog() != true) return;

        var sb = new StringBuilder();
        sb.AppendLine($"RULES {RulesText}");
        sb.AppendLine($"SIZE {Rows} {Columns}");
        for (int r = 0; r < Rows; r++)
        {
            for (int c = 0; c < Columns; c++)
            {
                sb.Append(_grid[r, c] ? 'O' : '.');
            }
            sb.AppendLine();
        }
        File.WriteAllText(dlg.FileName, sb.ToString());
    }

    private void LoadFromFile()
    {
        var dlg = new OpenFileDialog { Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*" };
        if (dlg.ShowDialog() != true) return;
        var lines = File.ReadAllLines(dlg.FileName);
        if (lines.Length < 3) { MessageBox.Show("Invalid file format."); return; }

        // Parse header
        var rulesLine = lines[0].Trim();
        if (rulesLine.StartsWith("RULES", StringComparison.OrdinalIgnoreCase))
        {
            RulesText = rulesLine.Substring(5).Trim();
            ApplyRules();
        }
        var sizeLine = lines[1].Trim();
        if (sizeLine.StartsWith("SIZE", StringComparison.OrdinalIgnoreCase))
        {
            var parts = sizeLine.Substring(4).Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && int.TryParse(parts[0], out int r) && int.TryParse(parts[1], out int c))
            {
                _rows = r; _columns = c; OnPropertyChanged(nameof(Rows)); OnPropertyChanged(nameof(Columns));
                BuildCells();
            }
        }

        // Parse grid
        for (int r = 0; r < Rows && (r + 2) < lines.Length; r++)
        {
            var line = lines[r + 2];
            for (int c = 0; c < Columns && c < line.Length; c++)
            {
                bool alive = line[c] == 'O' || line[c] == '1' || line[c] == '#';
                _grid[r, c] = alive;
                Cells[r * Columns + c].IsAlive = alive;
            }
        }
        Generation = 0; BornCount = 0; DiedCount = 0;
    }

    private void ZoomIn()
    {
        // Increase zoom by 25% or by a fixed step
        double step = ZoomLevel < 1.0 ? 0.25 : 0.5;
        ZoomLevel = Math.Min(ZoomLevel + step, 10.0);
    }

    private void ZoomOut()
    {
        // Decrease zoom by 25% or by a fixed step
        double step = ZoomLevel <= 1.0 ? 0.25 : 0.5;
        ZoomLevel = Math.Max(ZoomLevel - step, 0.1);
    }

    private void ZoomReset()
    {
        ZoomLevel = 1.0;
    }

    private void TakeScreenshot()
    {
        OnScreenshotRequested();
    }

    private void PlacePattern()
    {
        OnPlacePatternRequested();
    }

    public void PlacePatternOnGrid(Pattern pattern, int centerRow, int centerCol)
    {
        int startRow = centerRow - pattern.Height / 2;
        int startCol = centerCol - pattern.Width / 2;

        for (int r = 0; r < pattern.Height; r++)
        {
            for (int c = 0; c < pattern.Width; c++)
            {
                int targetRow = startRow + r;
                int targetCol = startCol + c;

                if (targetRow >= 0 && targetRow < Rows && targetCol >= 0 && targetCol < Columns)
                {
                    bool alive = pattern.Grid[r, c];
                    _grid[targetRow, targetCol] = alive;
                    int idx = targetRow * Columns + targetCol;
                    Cells[idx].IsAlive = alive;
                }
            }
        }
    }

    public event EventHandler? ScreenshotRequested;
    protected void OnScreenshotRequested()
        => ScreenshotRequested?.Invoke(this, EventArgs.Empty);

    public event EventHandler? PlacePatternRequested;
    protected void OnPlacePatternRequested()
        => PlacePatternRequested?.Invoke(this, EventArgs.Empty);

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
