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

namespace GameOfLife
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainViewModel VM { get; }
        private const int CellSize = 10;
        private Shape[,]? _shapes;
        
        public MainWindow()
        {
            InitializeComponent();
            VM = new MainViewModel();
            DataContext = VM;
            VM.PropertyChanged += VM_PropertyChanged;
            VM.ScreenshotRequested += VM_ScreenshotRequested;
            BuildCanvas();
            
            // Add mouse wheel zoom support - attach after InitializeComponent
            this.PreviewMouseWheel += Window_PreviewMouseWheel;
        }

        private void Window_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            // Check if Ctrl is pressed for zoom
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                
                // Zoom in/out based on wheel delta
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
                    
                    shape.MouseLeftButtonDown += (s, e) => VM.ToggleCell(cell);
                    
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
                default: // "Rectangle"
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

            // Disable anti-aliasing for crisp edges
            RenderOptions.SetEdgeMode(shape, EdgeMode.Aliased);

            // Bind to cell's Fill property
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

        private void VM_ScreenshotRequested(object? sender, EventArgs e)
        {
            TakeScreenshot();
        }

        private void TakeScreenshot()
        {
            try
            {
                // Ask the user where to save the screenshot
                var dlg = new SaveFileDialog
                {
                    Filter = "PNG Image (*.png)|*.png|JPEG Image (*.jpg)|*.jpg|BMP Image (*.bmp)|*.bmp",
                    FileName = $"game_of_life_{DateTime.Now:yyyyMMdd_HHmmss}.png",
                    DefaultExt = ".png"
                };

                if (dlg.ShowDialog() != true)
                    return;

                // Get the canvas dimensions (before zoom transform)
                double baseWidth = GameCanvas.Width;
                double baseHeight = GameCanvas.Height;

                if (baseWidth == 0 || baseHeight == 0)
                {
                    MessageBox.Show("Cannot take screenshot: Canvas has no size.", "Screenshot", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Apply zoom level to get actual render size
                double zoomLevel = VM.ZoomLevel;
                double width = baseWidth * zoomLevel;
                double height = baseHeight * zoomLevel;

                // Make sure we have at least 1 pixel
                int pixelWidth = Math.Max(1, (int)Math.Ceiling(width));
                int pixelHeight = Math.Max(1, (int)Math.Ceiling(height));

                // Create a render target bitmap with zoomed dimensions
                RenderTargetBitmap renderBitmap = new RenderTargetBitmap(
                    pixelWidth,
                    pixelHeight,
                    96d,
                    96d,
                    PixelFormats.Pbgra32);

                // Create a visual brush to render the canvas with its transform
                DrawingVisual drawingVisual = new DrawingVisual();
                using (DrawingContext drawingContext = drawingVisual.RenderOpen())
                {
                    VisualBrush visualBrush = new VisualBrush(GameCanvas);
                    drawingContext.DrawRectangle(visualBrush, null, new Rect(0, 0, pixelWidth, pixelHeight));
                }

                // Render the visual
                renderBitmap.Render(drawingVisual);

                // Determine the encoder based on file extension
                BitmapEncoder encoder;
                string ext = System.IO.Path.GetExtension(dlg.FileName).ToLowerInvariant();
                encoder = ext switch
                {
                    ".jpg" or ".jpeg" => new JpegBitmapEncoder { QualityLevel = 95 },
                    ".bmp" => new BmpBitmapEncoder(),
                    _ => new PngBitmapEncoder()
                };

                encoder.Frames.Add(BitmapFrame.Create(renderBitmap));

                // Save to file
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