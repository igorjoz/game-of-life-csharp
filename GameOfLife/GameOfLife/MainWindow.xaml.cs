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
using System.IO;
using Microsoft.Win32;

using GameOfLife.ViewModels;
using GameOfLife.Models;

namespace GameOfLife
{
    public partial class MainWindow : Window
    {
        public MainViewModel VM { get; }
        private const int CellSize = 10;
        private Shape[,]? _shapes;
        
        private bool _isPanning = false;
        private Point _panStartPoint;
        private double _panStartHorizontalOffset;
        private double _panStartVerticalOffset;
        
        public MainWindow()
        {
            InitializeComponent();
            VM = new MainViewModel();
            DataContext = VM;
            VM.PropertyChanged += VM_PropertyChanged;
            VM.ScreenshotRequested += VM_ScreenshotRequested;
            VM.PlacePatternRequested += VM_PlacePatternRequested;
            BuildCanvas();
            
            this.PreviewMouseWheel += Window_PreviewMouseWheel;
            
            GameCanvas.MouseDown += Canvas_MouseDown;
            GameCanvas.MouseMove += Canvas_MouseMove;
            GameCanvas.MouseUp += Canvas_MouseUp;
            GameCanvas.MouseLeave += Canvas_MouseLeave;
        }

        private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                
                double zoomDelta = e.Delta > 0 ? 0.1 : -0.1;
                VM.ZoomLevel = Math.Clamp(VM.ZoomLevel + zoomDelta, 0.1, 10.0);
            }
        }

        private void VM_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(VM.CellShape) || e.PropertyName == nameof(VM.CanvasRebuildTrigger))
            {
                BuildCanvas();
            }
        }

        private void BuildCanvas()
        {
            GameCanvas.Children.Clear();
            
            int expectedCount = VM.Rows * VM.Columns;
            if (VM.Cells.Count != expectedCount)
            {
                return;
            }
            
            _shapes = new Shape[VM.Rows, VM.Columns];

            for (int r = 0; r < VM.Rows; r++)
            {
                for (int c = 0; c < VM.Columns; c++)
                {
                    int index = r * VM.Columns + c;
                    var cell = VM.Cells[index];
                    var shape = CreateCell(cell);
                    
                    Canvas.SetLeft(shape, c * CellSize);
                    Canvas.SetTop(shape, r * CellSize);
                    
                    shape.MouseLeftButtonDown += (s, e) => 
                    {
                        if (_patternToPlace != null)
                        {
                            VM.PlacePatternOnGrid(_patternToPlace, cell.Row, cell.Col);
                            _patternToPlace = null;
                            GameCanvas.Cursor = Cursors.Arrow;
                            e.Handled = true;
                        }
                        else
                        {
                            VM.ToggleCell(cell);
                        }
                    };
                    
                    GameCanvas.Children.Add(shape);
                    _shapes[r, c] = shape;
                }
            }
        }

        private Shape CreateCell(CellViewModel cell)
        {
            Shape shape;
            switch (VM.CellShape)
            {
                case "Ellipse":
                    shape = new Ellipse();
                    break;
                case "Triangle":
                    shape = new Polygon
                    {
                        Points = new PointCollection
                        {
                            new Point(CellSize / 2.0, 0),
                            new Point(0, CellSize),
                            new Point(CellSize, CellSize)
                        }
                    };
                    break;
                default:
                    shape = new Rectangle();
                    break;
            }

            shape.Width = CellSize;
            shape.Height = CellSize;
            shape.Fill = cell.Fill;
            shape.Stroke = Brushes.Gray;
            shape.StrokeThickness = 0.5;
            shape.SnapsToDevicePixels = true;
            shape.UseLayoutRounding = true;

            RenderOptions.SetEdgeMode(shape, EdgeMode.Aliased);

            var binding = new Binding("Fill")
            {
                Source = cell,
                Mode = BindingMode.OneWay
            };
            shape.SetBinding(Shape.FillProperty, binding);

            return shape;
        }

        private void UpdateAllCellShapes()
        {
            BuildCanvas();
        }

        private void Cell_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is ContentPresenter cp && cp.DataContext is CellViewModel cell)
            {
                VM.ToggleCell(cell);
            }
        }

        private void VM_ScreenshotRequested(object? sender, EventArgs e)
        {
            TakeScreenshot();
        }

        private void VM_PlacePatternRequested(object? sender, EventArgs e)
        {
            OpenPatternWindow();
        }

        private void OpenPatternWindow()
        {
            var patternWindow = new PatternWindow();
            patternWindow.Owner = this;
            
            if (patternWindow.ShowDialog() == true && patternWindow.SelectedPattern != null)
            {
                if (patternWindow.PlaceAtCenter)
                {
                    int centerRow = VM.Rows / 2;
                    int centerCol = VM.Columns / 2;
                    VM.PlacePatternOnGrid(patternWindow.SelectedPattern, centerRow, centerCol);
                }
                else
                {
                    EnablePatternPlacementMode(patternWindow.SelectedPattern);
                }
            }
        }

        private Pattern? _patternToPlace = null;
        private void EnablePatternPlacementMode(Pattern pattern)
        {
            _patternToPlace = pattern;
            GameCanvas.Cursor = Cursors.Cross;
            MessageBox.Show($"Click on the board to place the pattern: {pattern.Name}\n\nThe pattern will be centered at the click position.", 
                "Place Pattern", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void Canvas_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.MiddleButton == MouseButtonState.Pressed)
            {
                var scrollViewer = FindScrollViewer(GameCanvas);
                if (scrollViewer != null)
                {
                    _isPanning = true;
                    _panStartPoint = e.GetPosition(this);
                    _panStartHorizontalOffset = scrollViewer.HorizontalOffset;
                    _panStartVerticalOffset = scrollViewer.VerticalOffset;
                    GameCanvas.Cursor = Cursors.SizeAll;
                    GameCanvas.CaptureMouse();
                    e.Handled = true;
                }
            }
        }

        private void Canvas_MouseMove(object sender, MouseEventArgs e)
        {
            if (_isPanning && e.MiddleButton == MouseButtonState.Pressed)
            {
                var scrollViewer = FindScrollViewer(GameCanvas);
                if (scrollViewer != null)
                {
                    Point currentPoint = e.GetPosition(this);
                    double deltaX = _panStartPoint.X - currentPoint.X;
                    double deltaY = _panStartPoint.Y - currentPoint.Y;
                    
                    scrollViewer.ScrollToHorizontalOffset(_panStartHorizontalOffset + deltaX);
                    scrollViewer.ScrollToVerticalOffset(_panStartVerticalOffset + deltaY);
                    e.Handled = true;
                }
            }
        }

        private void Canvas_MouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.MiddleButton == MouseButtonState.Released && _isPanning)
            {
                EndPanning();
                e.Handled = true;
            }
        }

        private void Canvas_MouseLeave(object sender, MouseEventArgs e)
        {
            if (_isPanning)
            {
                EndPanning();
            }
        }

        private void EndPanning()
        {
            _isPanning = false;
            GameCanvas.Cursor = Cursors.Arrow;
            GameCanvas.ReleaseMouseCapture();
        }

        private ScrollViewer? FindScrollViewer(DependencyObject child)
        {
            DependencyObject parent = VisualTreeHelper.GetParent(child);
            while (parent != null)
            {
                if (parent is ScrollViewer scrollViewer)
                {
                    return scrollViewer;
                }
                parent = VisualTreeHelper.GetParent(parent);
            }
            return null;
        }

        private void TakeScreenshot()
        {
            try
            {
                var dlg = new SaveFileDialog
                {
                    Filter = "PNG Image (*.png)|*.png|JPEG Image (*.jpg)|*.jpg|BMP Image (*.bmp)|*.bmp",
                    FileName = $"game_of_life_{DateTime.Now:yyyyMMdd_HHmmss}.png",
                    DefaultExt = ".png"
                };

                if (dlg.ShowDialog() != true)
                    return;

                double baseWidth = GameCanvas.Width;
                double baseHeight = GameCanvas.Height;

                if (baseWidth == 0 || baseHeight == 0)
                {
                    MessageBox.Show("Cannot take screenshot: Canvas has no size.", "Screenshot", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                double zoomLevel = VM.ZoomLevel;
                double width = baseWidth * zoomLevel;
                double height = baseHeight * zoomLevel;

                int pixelWidth = Math.Max(1, (int)Math.Ceiling(width));
                int pixelHeight = Math.Max(1, (int)Math.Ceiling(height));

                RenderTargetBitmap renderBitmap = new RenderTargetBitmap(
                    pixelWidth,
                    pixelHeight,
                    96d,
                    96d,
                    PixelFormats.Pbgra32);

                DrawingVisual drawingVisual = new DrawingVisual();
                using (DrawingContext drawingContext = drawingVisual.RenderOpen())
                {
                    VisualBrush visualBrush = new VisualBrush(GameCanvas);
                    drawingContext.DrawRectangle(visualBrush, null, new Rect(0, 0, pixelWidth, pixelHeight));
                }

                renderBitmap.Render(drawingVisual);

                BitmapEncoder encoder;
                string ext = System.IO.Path.GetExtension(dlg.FileName).ToLowerInvariant();
                encoder = ext switch
                {
                    ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
                    ".bmp" => new BmpBitmapEncoder(),
                    _ => new PngBitmapEncoder()
                };

                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                using (var fileStream = new FileStream(dlg.FileName, FileMode.Create))
                {
                    encoder.Save(fileStream);
                }

                MessageBox.Show($"Screenshot saved to:\n{dlg.FileName}", "Screenshot", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to save screenshot: {ex.Message}", "Screenshot Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}