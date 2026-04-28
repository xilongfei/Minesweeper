using System.Collections.Generic;
using AvaloniaApplication9.Models;

namespace AvaloniaApplication9.Models;

/// <summary>
/// 游戏难度级别
/// </summary>
public enum GameDifficulty
{
    Easy,      // 初级：9x9，10个雷
    Medium,    // 中级：16x16，40个雷
    Hard       // 高级：30x16，99个雷
}

/// <summary>
/// 游戏难度配置
/// </summary>
public static class GameSettings
{
    public static readonly Dictionary<GameDifficulty, (int Rows, int Cols, int Mines)> Configs = new()
    {
        { GameDifficulty.Easy, (9, 9, 10) },
        { GameDifficulty.Medium, (16, 16, 40) },
        { GameDifficulty.Hard, (16, 30, 99) }
    };

    public static (int Rows, int Cols, int Mines) GetConfig(GameDifficulty difficulty)
    {
        return Configs[difficulty];
    }
}
