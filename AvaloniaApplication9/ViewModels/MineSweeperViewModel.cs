using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using AvaloniaApplication9.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaApplication9.ViewModels;

public enum GameStatus { Ready, Playing, Won, Lost }

public partial class MineSweeperViewModel : ObservableObject
{
    private Cell[,]? _grid;
    private readonly Random _random = new();
    private DispatcherTimer? _timer;
    private int _elapsedSeconds;

    [ObservableProperty]
    private System.Collections.ObjectModel.ObservableCollection<Cell> _cells = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEasy))]
    [NotifyPropertyChangedFor(nameof(IsMedium))]
    [NotifyPropertyChangedFor(nameof(IsHard))]
    private GameDifficulty _difficulty = GameDifficulty.Easy;

    [ObservableProperty]
    private int _rows = 9;

    [ObservableProperty]
    private int _cols = 9;

    [ObservableProperty]
    private int _totalMines = 10;

    [ObservableProperty]
    private int _remainingMines = 10;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanInteract))]
    private GameStatus _status = GameStatus.Ready;

    [ObservableProperty]
    private string _statusText = "🎮 点击开始游戏";

    [ObservableProperty]
    private string _timeDisplay = "00:00";

    [ObservableProperty]
    private int _cellSize = 36;

    // ─── 响应式尺寸（由 View 注入 Border 实际尺寸，ViewModel 据此计算 CellSize）───
    [ObservableProperty]
    private double _availableWidth = 400;

    [ObservableProperty]
    private double _availableHeight = 400;

    // ─── 难度绑定属性（返回 bool? 以匹配 RadioButton.IsChecked 类型）───
    public bool? IsEasy   => Difficulty == GameDifficulty.Easy;
    public bool? IsMedium => Difficulty == GameDifficulty.Medium;
    public bool? IsHard   => Difficulty == GameDifficulty.Hard;

    /// <summary>游戏是否可以响应点击（Ready 或 Playing 状态）</summary>
    public bool CanInteract => Status is GameStatus.Ready or GameStatus.Playing;

    public MineSweeperViewModel()
    {
        InitializeTimer();
        StartNewGame();
    }

    // 当尺寸或行列数变化时，重新计算格子大小
    partial void OnAvailableWidthChanged(double value)  => RecalculateCellSize();
    partial void OnAvailableHeightChanged(double value) => RecalculateCellSize();
    partial void OnRowsChanged(int value)               => RecalculateCellSize();
    partial void OnColsChanged(int value)               => RecalculateCellSize();

    /// <summary>
    /// 根据 Border 可用区域和行列数动态计算 CellSize。
    /// Border 宽高由 View 注入，代表棋盘容器的实际像素尺寸。
    /// </summary>
    private void RecalculateCellSize()
    {
        if (Rows <= 0 || Cols <= 0) return;
        if (AvailableWidth <= 10 || AvailableHeight <= 10) return;

        // Border 内有 4px padding，减去 padding×2 = 8，再减去格子间距（每格左右各 1px margin）
        double innerWidth  = AvailableWidth  - 8;
        double innerHeight = AvailableHeight - 8;

        // 每个格子占 (size + 2margin) 宽/高，margin = 1px
        double cellByCols = (innerWidth  - Cols  * 2.0) / Cols;
        double cellByRows = (innerHeight - Rows * 2.0) / Rows;

        double maxCell = Math.Min(cellByCols, cellByRows);

        // 手机最小 16px（适应高级难度 30 列），桌面最大 50px
        CellSize = (int)Math.Clamp(maxCell, 16, 50);
    }

    private void InitializeTimer()
    {
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _timer.Tick += (_, _) =>
        {
            _elapsedSeconds++;
            TimeDisplay = FormatTime(_elapsedSeconds);
        };
    }

    private static string FormatTime(int s)
        => $"{s / 60:D2}:{s % 60:D2}";

    // ─── 难度切换命令 ───

    [RelayCommand]
    private void SetEasy()
    {
        if (Difficulty == GameDifficulty.Easy) { StartNewGame(); return; }
        Difficulty = GameDifficulty.Easy;
        StartNewGame();
    }

    [RelayCommand]
    private void SetMedium()
    {
        if (Difficulty == GameDifficulty.Medium) { StartNewGame(); return; }
        Difficulty = GameDifficulty.Medium;
        StartNewGame();
    }

    [RelayCommand]
    private void SetHard()
    {
        if (Difficulty == GameDifficulty.Hard) { StartNewGame(); return; }
        Difficulty = GameDifficulty.Hard;
        StartNewGame();
    }

    // ─── 开始新游戏 ───

    [RelayCommand]
    private void StartNewGame()
    {
        _timer?.Stop();
        _elapsedSeconds = 0;
        TimeDisplay     = "00:00";

        var config  = GameSettings.GetConfig(Difficulty);
        Rows        = config.Rows;
        Cols        = config.Cols;
        TotalMines  = config.Mines;
        RemainingMines = TotalMines;

        _grid = new Cell[Rows, Cols];
        var newCells = new List<Cell>(Rows * Cols);

        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                var cell = new Cell(r, c);
                _grid[r, c] = cell;
                newCells.Add(cell);
            }

        Cells  = new System.Collections.ObjectModel.ObservableCollection<Cell>(newCells);
        Status = GameStatus.Ready;
        StatusText = "🎮 点击开始游戏";

        // 尺寸已知时立即重算；否则等 View 注入后再算
        RecalculateCellSize();
    }

    // ─── 布雷（首次点击后，确保首击安全）───

    private void PlaceMines(int firstRow, int firstCol)
    {
        if (_grid == null) return;

        var positions = new List<(int r, int c)>(Rows * Cols);
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                // 首击格子及其 8 邻格不放雷
                if (Math.Abs(r - firstRow) > 1 || Math.Abs(c - firstCol) > 1)
                    positions.Add((r, c));

        int placed = 0;
        while (placed < TotalMines && positions.Count > 0)
        {
            int idx        = _random.Next(positions.Count);
            var (r, c)     = positions[idx];
            _grid[r, c].IsMine = true;
            positions.RemoveAt(idx);
            placed++;
        }

        // 计算所有格子的周围雷数
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
                if (!_grid[r, c].IsMine)
                    _grid[r, c].AdjacentMines = CountAdjacentMines(r, c);
    }

    private int CountAdjacentMines(int row, int col)
    {
        if (_grid == null) return 0;
        int count = 0;
        for (int dr = -1; dr <= 1; dr++)
            for (int dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                int nr = row + dr, nc = col + dc;
                if (nr >= 0 && nr < Rows && nc >= 0 && nc < Cols && _grid[nr, nc].IsMine)
                    count++;
            }
        return count;
    }

    // ─── 翻开格子 ───

    [RelayCommand]
    internal void LeftClick(Cell? cell)
    {
        if (cell == null) return;
        if (!CanInteract) return;
        if (cell.State == CellState.Flagged || cell.IsRevealed) return;

        // 第一次点击：布雷并启动计时
        if (Status == GameStatus.Ready)
        {
            PlaceMines(cell.Row, cell.Column);
            Status = GameStatus.Playing;
            _timer?.Start();
            StatusText = "🚩 标记雷  |  ⏱️ 计时中";
        }

        if (cell.IsMine)
        {
            GameOver(won: false);
            return;
        }

        RevealCell(cell);
        CheckWin();
    }

    // ─── 标记旗子 ───

    [RelayCommand]
    internal void RightClick(Cell? cell)
    {
        if (cell == null || !CanInteract) return;
        if (cell.IsRevealed) return;

        cell.ToggleFlag();
        cell.UpdateVisual(); // 立即更新 TextBlock
        RemainingMines = TotalMines - Cells.Count(c => c.State == CellState.Flagged);
    }

    // ─── 递归翻开空白区域 ───

    private void RevealCell(Cell cell)
    {
        if (cell.IsRevealed || cell.State == CellState.Flagged) return;
        cell.Reveal();
        cell.UpdateVisual();

        // 空白格（周围无雷）→ 递归翻开 8 邻格
        if (!cell.IsMine && cell.AdjacentMines == 0 && _grid != null)
        {
            for (int dr = -1; dr <= 1; dr++)
                for (int dc = -1; dc <= 1; dc++)
                {
                    if (dr == 0 && dc == 0) continue;
                    int nr = cell.Row + dr, nc = cell.Column + dc;
                    if (nr >= 0 && nr < Rows && nc >= 0 && nc < Cols)
                        RevealCell(_grid[nr, nc]);
                }
        }
    }

    // ─── 胜利检测 ───

    private void CheckWin()
    {
        // 所有非雷格子都已翻开 → 胜利
        bool allNonMinesRevealed = Cells.All(c => c.IsMine || c.IsRevealed);
        if (allNonMinesRevealed)
            GameOver(won: true);
    }

    // ─── 游戏结束 ───

    private void GameOver(bool won)
    {
        _timer?.Stop();
        Status = won ? GameStatus.Won : GameStatus.Lost;

        if (won)
        {
            StatusText = $"🎉 恭喜通关！用时 {TimeDisplay}";
            // 把所有雷格子都标记旗子（视觉反馈）
            foreach (var c in Cells.Where(c => c.IsMine))
            {
                c.State = CellState.Flagged;
                c.UpdateVisual();
            }
            RemainingMines = 0;
        }
        else
        {
            StatusText = "💥 游戏结束！点击重新开始";
            // 翻开所有雷（玩家看到所有雷的位置）
            foreach (var c in Cells.Where(c => c.IsMine))
            {
                c.Reveal();
                c.UpdateVisual();
            }
        }
    }

    /// <summary>按坐标获取格子（供外部工具调用）</summary>
    public Cell? GetCell(int row, int col)
    {
        if (_grid == null || row < 0 || row >= Rows || col < 0 || col >= Cols) return null;
        return _grid[row, col];
    }
}
