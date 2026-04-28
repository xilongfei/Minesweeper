using System;
using System.Globalization;
using Avalonia.Data.Converters;
using AvaloniaApplication9.Models;

namespace AvaloniaApplication9.Converters;

/// <summary>
/// 难度枚举转换器集合
/// </summary>
public static class EnumConverters
{
    public static readonly IsDifficultyConverter IsEasy = new(GameDifficulty.Easy);
    public static readonly IsDifficultyConverter IsMedium = new(GameDifficulty.Medium);
    public static readonly IsDifficultyConverter IsHard = new(GameDifficulty.Hard);
}

/// <summary>
/// 判断是否为指定难度
/// </summary>
public class IsDifficultyConverter : IValueConverter
{
    public GameDifficulty TargetDifficulty { get; }

    public IsDifficultyConverter(GameDifficulty difficulty)
    {
        TargetDifficulty = difficulty;
    }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is GameDifficulty difficulty)
        {
            return difficulty == TargetDifficulty;
        }
        return false;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool isChecked && isChecked)
        {
            return TargetDifficulty;
        }
        return Avalonia.Data.BindingOperations.DoNothing;
    }
}
