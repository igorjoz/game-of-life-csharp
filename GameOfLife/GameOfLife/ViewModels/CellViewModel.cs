using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace GameOfLife.ViewModels;

public class CellViewModel : INotifyPropertyChanged
{
    private bool _isAlive;
    private readonly MainViewModel _parent;

    public int Row { get; }
    public int Col { get; }

    public bool IsAlive
    {
        get => _isAlive;
        set
        {
            if (_isAlive == value) return;
            _isAlive = value;
            OnPropertyChanged();
        }
    }

    // Direct access to parent brushes for faster binding
    public Brush AliveBrush => _parent.AliveBrush;
    public Brush DeadBrush => _parent.DeadBrush;
    public Brush Fill => _isAlive ? AliveBrush : DeadBrush;

    public CellViewModel(int row, int col, MainViewModel parent, bool isAlive = false)
    {
        Row = row;
        Col = col;
        _parent = parent;
        _isAlive = isAlive;
        
        // Subscribe to parent color changes
        _parent.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainViewModel.AliveBrush) || 
                e.PropertyName == nameof(MainViewModel.DeadBrush))
            {
                OnPropertyChanged(nameof(Fill));
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        if (propertyName == nameof(IsAlive))
        {
            OnPropertyChanged(nameof(Fill));
        }
    }
}
