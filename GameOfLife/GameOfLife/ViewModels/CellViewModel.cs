using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace GameOfLife.ViewModels;

public class CellViewModel : INotifyPropertyChanged
{
    private bool _isAlive;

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

    public CellViewModel(int row, int col, bool isAlive = false)
    {
        Row = row;
        Col = col;
        _isAlive = isAlive;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
