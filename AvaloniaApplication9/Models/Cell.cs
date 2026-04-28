using Avalonia.Controls;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace AvaloniaApplication9.Models;

/// <summary>
/// 扫雷游戏格子状态
/// </summary>
public enum CellState
{
    Hidden,    // 未翻开
    Revealed,  // 已翻开
    Flagged    // 已标记（旗子）
}

/// <summary>
/// 扫雷游戏格子模型
/// 
/// 核心设计：Cell 持有 TextBlock 引用（由 View 在创建时注入），
/// Reveal() / ToggleFlag() 时直接更新 TextBlock 的内容，
/// 绕过绑定系统的属性变化通知链，100% 可靠。
/// </summary>
public partial class Cell : ObservableObject
{
    // ─── 状态字段 ────────────────────────────────────────────────

    [ObservableProperty]
    private bool _isMine;

    [ObservableProperty]
    private CellState _state = CellState.Hidden;

    [ObservableProperty]
    private int _adjacentMines;

    [ObservableProperty]
    private bool _isRevealed;

    // ─── 坐标（创建后不变）────────────────────────────────────────

    public int Row    { get; }
    public int Column { get; }

    // ─── 视觉引用（由 View 在创建 Button 时注入）────────────────────
    // 持有引用后，Reveal / ToggleFlag 直接更新 TextBlock，不走绑定

    public Button?  Button  { get; set; }
    public TextBlock? TextBlock { get; set; }

    // ─── 构造 ──────────────────────────────────────────────────────

    public Cell(int row, int column)
    {
        Row    = row;
        Column = column;
    }

    // ─── 公开方法 ──────────────────────────────────────────────────

    /// <summary>重置格子状态</summary>
    public void Reset()
    {
        IsMine        = false;
        State         = CellState.Hidden;
        AdjacentMines = 0;
        IsRevealed    = false;
    }

    /// <summary>翻开格子 — 直接更新 TextBlock，不依赖绑定</summary>
    public void Reveal()
    {
        if (State == CellState.Flagged) return;
        State      = CellState.Revealed;
        IsRevealed = true;
        UpdateVisual();
    }

    /// <summary>标记 / 取消标记 — 直接更新 TextBlock，不依赖绑定</summary>
    public void ToggleFlag()
    {
        if (State == CellState.Hidden)
            State = CellState.Flagged;
        else if (State == CellState.Flagged)
            State = CellState.Hidden;
        UpdateVisual();
    }

    /// <summary>
    /// 直接更新 TextBlock 外观（背景 + 文字 + 颜色）。
    /// 由 View 在 RevealCell / ToggleFlag 之后调用。
    /// </summary>
    public void UpdateVisual()
    {
        if (Button != null)   UpdateButtonBackground();
        if (TextBlock != null) UpdateTextBlockContent();
    }

    // ─── 内部更新 ──────────────────────────────────────────────────

    private void UpdateButtonBackground()
    {
        if (Button == null) return;

        // 设置背景色
        Button.Background = State switch
        {
            CellState.Hidden                   => new SolidColorBrush(Color.Parse("#B0C4D8")), // 蓝灰色：未翻开
            CellState.Flagged                  => new SolidColorBrush(Color.Parse("#FFB0B0")), // 粉红：已标记
            CellState.Revealed when IsMine     => new SolidColorBrush(Color.Parse("#FF4444")), // 红色：踩雷
            CellState.Revealed                 => new SolidColorBrush(Color.Parse("#F5F0E8")), // 米白：已翻开（明显不同）
            _                                  => new SolidColorBrush(Color.Parse("#B0C4D8"))
        };

        // 设置边框颜色，进一步增强区分度
        Button.BorderBrush = State switch
        {
            CellState.Hidden   => new SolidColorBrush(Color.Parse("#7090A8")), // 较深蓝灰边框，凸出感
            CellState.Flagged  => new SolidColorBrush(Color.Parse("#DD7070")),
            CellState.Revealed => new SolidColorBrush(Color.Parse("#C8BEA8")), // 浅棕边框，凹陷感
            _                  => new SolidColorBrush(Color.Parse("#7090A8"))
        };

        // 翻开的格子不可交互，视觉上也要有所区别（不显示 hover 手型光标）
        Button.Cursor = State == CellState.Revealed
            ? new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow)
            : new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Hand);
    }

    private void UpdateTextBlockContent()
    {
        if (TextBlock == null) return;

        TextBlock.Text = State switch
        {
            CellState.Flagged                          => "🚩",
            CellState.Revealed when IsMine            => "💣",
            CellState.Revealed when AdjacentMines > 0 => AdjacentMines.ToString(),
            _                                         => ""
        };

        TextBlock.Foreground = (State == CellState.Revealed && !IsMine && AdjacentMines > 0)
            ? AdjacentMines switch
            {
                1 => new SolidColorBrush(Color.Parse("#0000DD")),
                2 => new SolidColorBrush(Color.Parse("#007700")),
                3 => new SolidColorBrush(Color.Parse("#DD0000")),
                4 => new SolidColorBrush(Color.Parse("#000088")),
                5 => new SolidColorBrush(Color.Parse("#880000")),
                6 => new SolidColorBrush(Color.Parse("#007777")),
                _ => new SolidColorBrush(Color.Parse("#222222")),
            }
            : Brushes.Black;
    }
}
