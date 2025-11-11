using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using GameOfLife.Models;

namespace GameOfLife;

public partial class PatternWindow : Window
{
    private List<Pattern> _allPatterns;
    private List<Pattern> _filteredPatterns;
    public Pattern? SelectedPattern { get; private set; }
    public bool PlaceAtCenter { get; private set; }

    public PatternWindow()
    {
        InitializeComponent();
        _allPatterns = Pattern.GetBuiltInPatterns();
        _filteredPatterns = new List<Pattern>(_allPatterns);
        UpdatePatternList();
    }

    private void CategoryComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_allPatterns == null) return;
        
        if (CategoryComboBox.SelectedItem is ComboBoxItem item)
        {
            string category = item.Content.ToString() ?? "All";
            
            if (category == "All")
            {
                _filteredPatterns = new List<Pattern>(_allPatterns);
            }
            else
            {
                _filteredPatterns = _allPatterns.Where(p => p.Category == category).ToList();
            }
            
            UpdatePatternList();
        }
    }

    private void UpdatePatternList()
    {
        PatternListBox.ItemsSource = null;
        PatternListBox.ItemsSource = _filteredPatterns;
    }

    private void PatternListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PatternListBox.SelectedItem is Pattern pattern)
        {
            SelectedPattern = pattern;
            RenderPatternPreview(pattern);
        }
    }

    private void RenderPatternPreview(Pattern pattern)
    {
        // Find the selected ListBoxItem and its Canvas
        var listBoxItem = PatternListBox.ItemContainerGenerator.ContainerFromItem(pattern) as ListBoxItem;
        if (listBoxItem == null) return;

        var canvas = FindVisualChild<Canvas>(listBoxItem);
        if (canvas == null) return;

        canvas.Children.Clear();

        // Calculate cell size to fit the pattern in the preview
        double maxWidth = 200;
        double maxHeight = 100;
        double cellWidth = Math.Min(maxWidth / pattern.Width, maxHeight / pattern.Height);
        double cellHeight = cellWidth;

        // Center the pattern in the canvas
        double offsetX = (maxWidth - (pattern.Width * cellWidth)) / 2;
        double offsetY = (maxHeight - (pattern.Height * cellHeight)) / 2;

        var aliveBrush = new SolidColorBrush(Colors.LimeGreen);
        aliveBrush.Freeze();

        for (int r = 0; r < pattern.Height; r++)
        {
            for (int c = 0; c < pattern.Width; c++)
            {
                if (pattern.Grid[r, c])
                {
                    var rect = new Rectangle
                    {
                        Width = cellWidth,
                        Height = cellHeight,
                        Fill = aliveBrush,
                        Stroke = Brushes.Gray,
                        StrokeThickness = 0.5
                    };

                    Canvas.SetLeft(rect, offsetX + c * cellWidth);
                    Canvas.SetTop(rect, offsetY + r * cellHeight);
                    canvas.Children.Add(rect);
                }
            }
        }
    }

    private static T? FindVisualChild<T>(DependencyObject parent) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is T typedChild)
                return typedChild;

            var result = FindVisualChild<T>(child);
            if (result != null)
                return result;
        }
        return null;
    }

    private void PlaceAtCenter_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPattern != null)
        {
            PlaceAtCenter = true;
            DialogResult = true;
            Close();
        }
        else
        {
            MessageBox.Show("Please select a pattern first.", "No Pattern Selected", 
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        if (SelectedPattern != null)
        {
            // User selected a pattern and clicked "Click to Place" - enable click-to-place mode
            PlaceAtCenter = false;
            DialogResult = true;
        }
        else
        {
            MessageBox.Show("Please select a pattern first.", "No Pattern Selected", 
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
