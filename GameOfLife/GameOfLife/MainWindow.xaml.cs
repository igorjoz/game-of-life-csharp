using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

using GameOfLife.ViewModels;

namespace GameOfLife
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainViewModel VM { get; }
        private const int CellSize = 10;
        private Rectangle[,]? _rectangles;
        
        public MainWindow()
        {
            InitializeComponent();
            VM = new MainViewModel();
            DataContext = VM;
            VM.PropertyChanged += VM_PropertyChanged;
            BuildCanvas();
        }

        private void VM_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(VM.Rows) || e.PropertyName == nameof(VM.Columns))
            {
                BuildCanvas();
            }
            else if (e.PropertyName == nameof(VM.CellShape))
            {
                UpdateAllCellShapes();
            }
        }

        private void BuildCanvas()
        {
            GameCanvas.Children.Clear();
            _rectangles = new Rectangle[VM.Rows, VM.Columns];

            for (int r = 0; r < VM.Rows; r++)
            {
                for (int c = 0; c < VM.Columns; c++)
                {
                    var cell = VM.Cells[r * VM.Columns + c];
                    var rect = CreateCellShape(cell);
                    
                    Canvas.SetLeft(rect, c * CellSize);
                    Canvas.SetTop(rect, r * CellSize);
                    
                    rect.MouseLeftButtonDown += (s, e) => VM.ToggleCell(cell);
                    
                    GameCanvas.Children.Add(rect);
                    _rectangles[r, c] = rect;
                }
            }
        }

        private Rectangle CreateCellShape(CellViewModel cell)
        {
            var rect = new Rectangle
            {
                Width = CellSize,
                Height = CellSize,
                Fill = cell.Fill,
                Stroke = Brushes.Gray,
                StrokeThickness = 0.5,
                SnapsToDevicePixels = true,
                UseLayoutRounding = true
            };

            // Disable anti-aliasing for crisp edges
            RenderOptions.SetEdgeMode(rect, EdgeMode.Aliased);

            // Bind to cell's Fill property
            var binding = new Binding("Fill")
            {
                Source = cell,
                Mode = BindingMode.OneWay
            };
            rect.SetBinding(Rectangle.FillProperty, binding);

            return rect;
        }

        private void UpdateAllCellShapes()
        {
            // For now, we'll just keep rectangles. If you want to support ellipses,
            // we'd need to clear and rebuild the canvas
            BuildCanvas();
        }

        private void Cell_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is ContentPresenter cp && cp.DataContext is CellViewModel cell)
            {
                VM.ToggleCell(cell);
            }
        }
    }
}