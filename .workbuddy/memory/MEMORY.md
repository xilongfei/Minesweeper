# 长期记忆

## 开发环境

- **系统 PATH dotnet**：C:\Program Files\dotnet\dotnet.exe → .NET 8.0.200
- **.NET 10 用户级安装路径**：`C:\Users\xilongfei\.dotnet\dotnet.exe` → 10.0.102
- 编译 Avalonia 12 项目必须使用 `C:\Users\xilongfei\.dotnet\dotnet.exe`，不能直接用 `dotnet`

## 项目信息

- **项目**：AvaloniaApplication9（Avalonia 12.0.1 扫雷游戏，Desktop + Android 双平台）
- **目标框架**：net10.0 (主/Desktop)，net10.0-android (Android)
- **Avalonia 版本**：12.0.1（需要 .NET 10）
- **CommunityToolkit.Mvvm**：8.4.0

## 关键文件结构

- 游戏逻辑：`AvaloniaApplication9/ViewModels/MineSweeperViewModel.cs`
- 游戏UI（代码构建）：`AvaloniaApplication9/Views/MineSweeperView.axaml.cs`
- Android 入口：`AvaloniaApplication9.Android/Application.cs`（继承 `AvaloniaAndroidApplication<App>`）

## 扫雷游戏架构（2026-04-27 最终版）

### 核心设计原则
- **Cell 直接持有 TextBlock 引用，Reveal/ToggleFlag 时直接更新**：Cell 增加 `TextBlock?` 和 `Button?` 属性，View 在 `CreateCellButton()` 时注入，Cell 的 `Reveal()`/`ToggleFlag()` 方法末尾调用 `UpdateVisual()` 直接修改 TextBlock.Text/Foreground 和 Button.Background，100% 可靠，完全绕过 Binding 系统
- **code-behind 只做三件事**：① 监听 Rows/Cols/CellSize 变化 → `RebuildBoard()` 重建棋盘；② 把 Border 实际尺寸注入 ViewModel；③ 处理指针事件
- **`_longPressFired` 标志**：防止长按触发后、手指抬起时再次触发短按翻开

### 自适应尺寸计算
ViewModel.`RecalculateCellSize()`：`CellSize = Clamp(min(可用宽/Cols, 可用高/Rows) - 间距, 20, 50)`  
View 在 `OnGameBoardBorderSizeChanged` 和 `OnLoaded` 时注入 Border 实际尺寸。

### CanInteract 属性
`Status == Ready || Playing` 时为 true，游戏结束后阻止任何点击。

## 编译命令（正确方式）

```powershell
# Desktop
C:\Users\xilongfei\.dotnet\dotnet.exe build AvaloniaApplication9.Desktop\AvaloniaApplication9.Desktop.csproj

# Android
C:\Users\xilongfei\.dotnet\dotnet.exe build AvaloniaApplication9.Android\AvaloniaApplication9.Android.csproj
```

## 常见问题修复

### RadioButton IsChecked 绑定错误
**错误**：`Invalid markup extension type: expected type is 'bool?', actual type is 'CompiledBinding'`

**原因**：`RadioButton.IsChecked` 是 `bool?` 类型，绑定的属性必须是 `bool?`

**解决**：ViewModel 中与 RadioButton 绑定的属性返回 `bool?`：
```csharp
// 错误 ❌
public bool IsEasy => Difficulty == GameDifficulty.Easy;

// 正确 ✅
public bool? IsEasy => Difficulty == GameDifficulty.Easy;
```
