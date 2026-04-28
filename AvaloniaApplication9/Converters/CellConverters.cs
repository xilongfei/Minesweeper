using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;
using AvaloniaApplication9.Models;

namespace AvaloniaApplication9.Converters;

/// <summary>
/// 格子背景颜色转换器
/// </summary>
public class CellBackgroundConverter : IValueConverter
{
    public static readonly CellBackgroundConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CellState state)
            return Brushes.LightGray;

        return state switch
        {
            CellState.Hidden => new SolidColorBrush(Color.Parse("#E0E0E0")),
            CellState.Flagged => new SolidColorBrush(Color.Parse("#FFE0E0")),
            CellState.Revealed => new SolidColorBrush(Color.Parse("#F5F5F5")),
            _ => Brushes.LightGray
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 格子内容转换器
/// </summary>
public class CellContentConverter : IValueConverter
{
    public static readonly CellContentConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not CellState state)
            return "";

        return state switch
        {
            CellState.Hidden => "",
            CellState.Flagged => "🚩",
            CellState.Revealed when value is Cell cell && cell.IsMine => "💣",
            CellState.Revealed when value is Cell cell && cell.AdjacentMines > 0 => cell.AdjacentMines.ToString(),
            CellState.Revealed => "",
            _ => ""
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// 数字颜色转换器
/// </summary>
public class NumberColorConverter : IValueConverter
{
    public static readonly NumberColorConverter Instance = new();

    private static readonly Dictionary<int, string> NumberColors = new()
    {
        { 1, "#0000FF" },
        { 2, "#008000" },
        { 3, "#FF0000" },
        { 4, "#000080" },
        { 5, "#800000" },
        { 6, "#008080" },
        { 7, "#000000" },
        { 8, "#808080" }
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is int number && NumberColors.TryGetValue(number, out var colorHex))
        {
            return new SolidColorBrush(Color.Parse(colorHex));
        }
        return Brushes.Black;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
