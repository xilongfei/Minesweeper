using System;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using AvaloniaApplication9.Models;
using AvaloniaApplication9.ViewModels;
using HA = Avalonia.Layout.HorizontalAlignment;
using VA = Avalonia.Layout.VerticalAlignment;

namespace AvaloniaApplication9.Views;

/// <summary>
/// 扫雷视图 code-behind
/// 
/// 棋盘由 code-behind 动态生成 Grid + Button。
/// Cell 持有 TextBlock 引用（注入），Reveal/ToggleFlag 时直接更新，
/// 彻底绕过绑定系统的属性通知链，100% 可靠。
/// 
/// 只负责：
///   1. 监听 Rows / Cols / CellSize 变化 → 重建棋盘
///   2. 把 GameBoardBorder 实际尺寸注入 ViewModel
///   3. 处理格子点击（左键翻开 / 右键或长按标记）
/// </summary>
public partial class MineSweeperView : UserControl
{
    private MineSweeperViewModel? _vm;

    // 当前棋盘 Grid（每次新游戏重建）
    private Grid? _boardGrid;

    // ─── 长按检测 ───
    private Button?          _pressedButton;
    private DateTime          _pressStartTime;
    private DispatcherTimer?  _longPressTimer;
    private bool              _longPressFired;

    public MineSweeperView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded             += OnLoaded;
    }

    // ════════════════════════════════════════════════════════════════════
    //  DataContext
    // ════════════════════════════════════════════════════════════════════

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (DataContext is not MineSweeperViewModel vm) return;

        // 取消旧 VM 监听
        if (_vm != null)
            _vm.PropertyChanged -= OnVmPropertyChanged;

        _vm = vm;
        _vm.PropertyChanged += OnVmPropertyChanged;

        RebuildBoard();
        InjectAvailableSize();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // Cells / Rows / Cols / CellSize 变化时重建棋盘
        if (e.PropertyName is nameof(MineSweeperViewModel.Cells)
                           or nameof(MineSweeperViewModel.Rows)
                           or nameof(MineSweeperViewModel.Cols)
                           or nameof(MineSweeperViewModel.CellSize))
        {
            Dispatcher.UIThread.Post(RebuildBoard);
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  尺寸注入
    // ════════════════════════════════════════════════════════════════════

    private void OnLoaded(object? sender, EventArgs e) => InjectAvailableSize();

    private void OnGameBoardBorderSizeChanged(object? sender, SizeChangedEventArgs e)
        => InjectAvailableSize();

    private void InjectAvailableSize()
    {
        if (_vm == null) return;
        var border = this.FindControl<Border>("GameBoardBorder");
        if (border == null) return;

        var w = border.Bounds.Width;
        var h = border.Bounds.Height;

        if (w > 10 && h > 10)
        {
            _vm.AvailableWidth  = w;
            _vm.AvailableHeight = h;
        }
        else if (Bounds.Width > 10)
        {
            _vm.AvailableWidth  = Bounds.Width;
            _vm.AvailableHeight = Bounds.Height;
        }
    }

    // ════════════════════════════════════════════════════════════════════
    //  棋盘构建
    // ════════════════════════════════════════════════════════════════════

    private void RebuildBoard()
    {
        if (_vm == null) return;

        var container = this.FindControl<Panel>("BoardContainer");
        if (container == null) return;

        // 清除旧棋盘
        container.Children.Clear();
        _boardGrid = null;

        int rows     = _vm.Rows;
        int cols     = _vm.Cols;
        int cellSize = _vm.CellSize;
        var cells    = _vm.Cells;

        if (rows <= 0 || cols <= 0 || cells.Count == 0) return;

        // 创建 Grid
        var grid = new Grid();
        for (int c = 0; c < cols; c++)
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        for (int r = 0; r < rows; r++)
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));

        foreach (var cell in cells)
        {
            var btn = CreateCellButton(cell, cellSize);
            Grid.SetRow(btn, cell.Row);
            Grid.SetColumn(btn, cell.Column);
            grid.Children.Add(btn);
        }

        _boardGrid = grid;
        container.Children.Add(grid);
    }

    /// <summary>
    /// 为一个 Cell 创建 Button，并注入 TextBlock 引用。
    /// TextBlock 后续由 Cell.Reveal() / Cell.ToggleFlag() 直接更新。
    /// </summary>
    private Button CreateCellButton(Cell cell, int cellSize)
    {
        // TextBlock：显示文字
        var tb = new TextBlock
        {
            FontWeight          = FontWeight.Bold,
            FontSize            = Math.Max(10, cellSize * 0.45),
            HorizontalAlignment  = HA.Center,
            VerticalAlignment   = VA.Center,
            TextAlignment       = Avalonia.Media.TextAlignment.Center,
        };

        // 把 TextBlock 注入 Cell（关键！后续 Reveal/ToggleFlag 直接用它）
        cell.TextBlock = tb;

        // 初始背景色
        var btn = new Button
        {
            Width                   = cellSize,
            Height                  = cellSize,
            Padding                 = new Thickness(0),
            Margin                  = new Thickness(1),
            Tag                     = cell,
            Classes                 = { "cell-btn" },
            HorizontalContentAlignment = HA.Center,
            VerticalContentAlignment   = VA.Center,
            Content                 = tb,
            Background              = new SolidColorBrush(Color.Parse("#C8C8C8")),  // 中灰：未翻开
            BorderBrush             = new SolidColorBrush(Color.Parse("#666666")),  // 深灰边框
        };

        // 把 Button 也注入 Cell
        cell.Button = btn;

        // ── PointerPressed 处理桌面端右键和所有端的长按计时 ──
        btn.AddHandler(PointerPressedEvent,  OnCellPointerPressed,  handledEventsToo: true);
        btn.AddHandler(PointerReleasedEvent, OnCellPointerReleased, handledEventsToo: true);

        // ── Tapped 处理触摸短按（移动端主要方式）──
        btn.AddHandler(TappedEvent, OnCellTapped, handledEventsToo: true);

        return btn;
    }

    // ════════════════════════════════════════════════════════════════════
    //  格子指针事件
    // ════════════════════════════════════════════════════════════════════

    private void OnCellPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (_vm == null || sender is not Button btn) return;
        if (!_vm.CanInteract) return;

        // ── 已翻开的格子：不响应任何操作 ──
        if (btn.Tag is Cell { State: CellState.Revealed }) { e.Handled = true; return; }

        var props = e.GetCurrentPoint(null).Properties;
        var pointerType = e.Pointer.Type;

        // ── 桌面端：右键点击 → 立即标记 ──
        if (props.IsRightButtonPressed && pointerType != PointerType.Touch)
        {
            if (btn.Tag is Cell cell)
                _vm.RightClick(cell);
            e.Handled = true;
            return;
        }

        // ── 开始长按计时 ──
        _pressedButton  = btn;
        _pressStartTime = DateTime.Now;
        _longPressFired = false;

        StopLongPressTimer();
        _longPressTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _longPressTimer.Tick += OnLongPressTimerTick;
        _longPressTimer.Start();

        e.Handled = true;
    }

    private void OnLongPressTimerTick(object? sender, EventArgs e)
    {
        StopLongPressTimer();
        _longPressFired = true;

        // 长按触发 → 标记
        if (_vm != null && _vm.CanInteract && _pressedButton?.Tag is Cell cell)
        {
            _vm.RightClick(cell);
        }
        _pressedButton = null;
    }

    private void OnCellPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (_vm == null || sender is not Button btn) return;

        StopLongPressTimer();

        // ── 已翻开的格子：忽略 ──
        if (btn.Tag is Cell { State: CellState.Revealed }) { e.Handled = true; return; }

        // ── 短按（未触发长按）→ 翻开 ──
        if (!_longPressFired)
        {
            var elapsed = (DateTime.Now - _pressStartTime).TotalMilliseconds;
            if (elapsed < 800 && btn.Tag is Cell cell && _vm.CanInteract)
                _vm.LeftClick(cell);
        }

        _pressedButton  = null;
        _longPressFired = false;

        e.Handled = true;
    }

    // ════════════════════════════════════════════════════════════════════
    //  Tapped 事件处理（移动端触摸短按）
    // ════════════════════════════════════════════════════════════════════

    private void OnCellTapped(object? sender, TappedEventArgs e)
    {
        if (_vm == null || sender is not Button btn) return;
        if (!_vm.CanInteract) return;

        // ── 已翻开的格子：不响应 ──
        if (btn.Tag is Cell { State: CellState.Revealed }) { e.Handled = true; return; }

        // 如果已经通过长按处理过，跳过
        if (_longPressFired || _pressedButton == null)
        {
            _longPressFired = false;
            return;
        }

        // 短按 → 翻开
        if (btn.Tag is Cell cell)
        {
            _vm.LeftClick(cell);
        }

        e.Handled = true;
    }

    private void StopLongPressTimer()
    {
        _longPressTimer?.Stop();
        _longPressTimer = null;
    }
}
