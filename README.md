# Minesweeper — Avalonia 跨平台扫雷

基于 **Avalonia 12** 的跨平台扫雷游戏，采用 **MVVM** 架构，支持 Windows 桌面、Android、浏览器（WASM）与 iOS，界面自适应，兼顾鼠标操作与触摸操作。

---

## 1. 技术栈

| 项目 | 技术 / 版本 |
| --- | --- |
| 运行时 | .NET 10 |
| UI 框架 | Avalonia 12.0.1（FluentTheme + Inter 字体） |
| MVVM 框架 | CommunityToolkit.Mvvm 8.4.0（`ObservableProperty` / `RelayCommand`） |
| 依赖管理 | `Directory.Packages.props` 集中包版本管理 |
| 数据绑定 | Avalonia 绑定（本项目关闭默认编译绑定） |
| 开发环境 | JetBrains Rider |

---

## 2. 解决方案结构

仓库根目录为 `Minesweeper/`，包含解决方案文件 `Minesweeper.sln` 与 `Minesweeper.slnx`：

| 项目 | 说明 |
| --- | --- |
| `Minesweeper/` | 核心共享库：模型、ViewModel、视图、全局样式，各平台共用 |
| `Minesweeper.Desktop/` | Windows / macOS / Linux 桌面入口 |
| `Minesweeper.Android/` | Android 入口（Activity、Manifest、图标） |
| `Minesweeper.Browser/` | 浏览器 WASM 入口（wwwroot 静态资源） |
| `Minesweeper.iOS/` | iOS 入口（AppDelegate、Info.plist 等） |

### 核心库文件

| 文件 | 职责 |
| --- | --- |
| `Models/Cell.cs` | 格子模型：`CellState` 状态、雷标记、周围雷数，直接刷新自身外观 |
| `Models/GameSettings.cs` | 难度枚举与配置（行列、雷数） |
| `ViewModels/MineSweeperViewModel.cs` | 游戏核心：布雷、翻开、插旗、胜负、计时、难度切换、尺寸计算 |
| `ViewModels/MainViewModel.cs` | 主窗口 ViewModel |
| `ViewModels/ViewModelBase.cs` | ViewModel 基类 |
| `Views/MineSweeperView.axaml(.cs)` | 游戏页面：控制栏 + 棋盘容器；code-behind 构建棋盘、处理输入 |
| `Views/MainWindow.axaml(.cs)` / `MainView.axaml(.cs)` | 主窗口与根视图 |
| `Converters/CellConverters.cs` | 格子背景、内容、数字颜色转换器 |
| `Converters/EnumConverters.cs` | 枚举相关转换器 |
| `ViewLocator.cs` | ViewModel → View 自动定位 |
| `App.axaml` | FluentTheme、`cell-btn` 样式与全局转换器资源 |
| `GlobalUsings.cs` | 全局 using 声明 |

---

## 3. 功能特性

- **经典玩法**：首次点击安全（首击格及周围 8 格不放雷），左键 / 轻触翻开，右键 / 长按插旗。
- **三档难度**：

  | 难度 | 棋盘 | 雷数 |
  | --- | --- | --- |
  | 初级 | 9 × 9 | 10 |
  | 中级 | 16 × 16 | 40 |
  | 高级 | 16 × 30 | 99 |

- **空白区递归展开**：点到周围无雷的格子时自动展开相邻区域。
- **胜负反馈**：翻开所有非雷格即胜利（自动为所有雷插旗）；踩雷则显示所有雷的位置。
- **状态栏**：剩余雷数、状态提示、计时器。
- **响应式棋盘**：格子边长随容器尺寸和行列数动态计算（16px ~ 50px），手机端无需左右滑动即可看全；外层 `ScrollViewer` 兜底。
- **移动端长按标记**：长按 500ms 插旗，短按翻开，与桌面右键互不冲突。
- **重新开始**：重置棋盘、清空状态、归零计时与雷数；切换难度同样重建棋盘。

---

## 4. 架构设计

### 4.1 MVVM 分层

- **Model**：`Cell` 描述格子自身数据与外观刷新，不关心游戏流程；`GameSettings` 提供难度配置。
- **ViewModel**：`MineSweeperViewModel` 承载全部规则，暴露 `Cells`、`Rows`、`Cols`、`CellSize`、`AvailableWidth/Height`、`Status`、`RemainingMines`、`TimeDisplay` 等属性以及 `StartNewGameCommand`、`SetEasy/Medium/HardCommand`、`LeftClick`、`RightClick`。
- **View**：`MineSweeperView.axaml` 负责布局，`MineSweeperView.axaml.cs` 负责构建棋盘与输入处理，两者通过 `App.axaml` 的 `ViewLocator` / 转换器协同。

### 4.2 棋盘构建

棋盘由 code-behind 动态生成，而非在 XAML 中静态布局：

- `RebuildBoard()` 清空 `BoardContainer.Children` 后按 `Rows × Cols` 生成 `Grid + Button`，按钮 `Tag` 指向对应 `Cell`。
- ViewModel 的 `Cells / Rows / Cols / CellSize` 任一变化都会触发重建，因此“重新开始”和“切换难度”都能立即得到全新棋盘。
- `Cell` 持有自己的 `TextBlock` 与 `Button` 引用，`Reveal()` / `ToggleFlag()` 直接调用 `UpdateVisual()` 更新背景、边框、文字与颜色，绕过绑定通知链，确保数字必定显示。

### 4.3 尺寸自适应

`MineSweeperView` 把 `GameBoardBorder` 的实际宽高注入 ViewModel 的 `AvailableWidth/Height`；`RecalculateCellSize()` 扣除内边距与格子间距后按行列取最小值，并限制在 16px ~ 50px，保证高级难度 30 列也能完整显示。

### 4.4 事件处理

所有输入集中在 `MineSweeperView.axaml.cs`：

- `PointerPressed` / `PointerReleased`：桌面右键立即标记；按下时启动长按计时器，抬起时按持续时间区分短按与长按。
- `Tapped`：作为移动端触摸短按的补充路径。
- 已翻开格子（`CellState.Revealed`）在事件入口直接 `e.Handled = true` 拦截，同时保持 `IsEnabled = true` 以保留清晰轮廓。
- `CanInteract` 仅在 `Ready` / `Playing` 状态为 `true`，游戏结束后禁止操作。

---

## 5. 视觉设计

| 状态 | 背景色 | 边框色 |
| --- | --- | --- |
| 未翻开（Hidden） | `#C8C8C8` | `#666666` |
| 已标记（Flagged） | `#FFB0B0` | `#DD7070` |
| 已翻开普通格（Revealed） | `#E0E0E0` | `#AAAAAA` |
| 已翻开雷（Revealed + Mine） | `#CC2222` | `#AAAAAA` |

数字使用暗色系（深蓝 `#1133CC`、深绿 `#117711`、深红 `#CC1111` 等）以便在浅灰背景上清晰辨识。`App.axaml` 中的 `Button.cell-btn` 样式覆盖了 FluentTheme 默认按钮及 `ContentPresenter` 的背景，防止悬停 / 按下 / 禁用状态改变格子本色。

---

## 6. 构建与运行

```bash
# 在项目根目录（Minesweeper/）执行

# 还原依赖并编译整个解决方案
dotnet restore
dotnet build Minesweeper.sln

# 运行桌面端
dotnet run --project Minesweeper.Desktop

# 运行浏览器版
dotnet run --project Minesweeper.Browser
```

Android / iOS 端需安装对应的 .NET 工作负载（Android / iOS workload），配置签名与部署参数后，通过 IDE 或 `dotnet build -t:Install` 部署到设备 / 模拟器。

---

## 7. 已处理的关键问题

开发过程中解决的主要问题，供维护参考：

1. **左键无法翻开 / 数字不显示**：改为 code-behind 构建按钮，`Cell` 直接刷新视觉。
2. **重新开始不清空棋盘**：监听 `Cells` 属性变化触发 `RebuildBoard()`。
3. **手机端显示不全 / 需左右滑动**：动态格子尺寸 + `ScrollViewer`。
4. **移动端长按无效**：`PointerPressed/Released` + 定时器区分短按与长按。
5. **FluentTheme 覆盖按钮背景**：`cell-btn` 样式覆盖默认模板与 `ContentPresenter` 背景。
6. **已翻开格子轮廓消失**：保持 `IsEnabled = true`，改在事件层拦截操作。
7. **编译 / IDE 类型告警**：`IsEasy/IsMedium/IsHard` 返回 `bool?` 匹配 `RadioButton.IsChecked`；剩余雷数绑定使用 `StringFormat`；关闭默认编译绑定。
8. **Avalonia 12 API 差异**：移除不存在的 `WithDeveloperTools()`；删除导致 `x:Class` 重复的手动 axaml 资源引用。
