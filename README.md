# ChatGPT 用量悬浮窗

[简体中文](README.md) | [English](README-en.md)

一个面向 Windows 的轻量用量显示工具，每 10 秒在线刷新 ChatGPT 的 `5H` 和 `7D` 剩余额度。支持悬浮窗、屏幕边缘胶囊和任务栏组件。

> 本项目不是 OpenAI 官方应用，使用 ChatGPT 内部用量接口。接口不可用时会直接显示错误，不使用本地数据或旧结果兜底。

## 功能

- 同时显示 `5H`、`7D` 剩余百分比和重置时间；没有 5 小时限制时显示 `∞`。
- 自动识别 Plus / Pro 套餐，也可手动选择 Pro 5x 或 Pro 20x。
- 支持悬浮窗、边缘胶囊和任务栏组件，右键菜单可快速切换。
- 支持浅色、深色、自动主题，以及中文、英文界面。
- 支持透明度、开机自启动、显示隐藏和托盘退出。
- 单个 WinForms EXE，无第三方 NuGet 依赖。

## 界面

### 悬浮窗

显示套餐、两段额度、进度条和重置倒计时，可自由拖动。

![深色中文悬浮窗](readme-assets/floating-window.png)

### 边缘胶囊

拖到屏幕边缘后自动收缩，只保留 `5H` 和 `7D`；可以沿边缘移动，也可以向内甩动解锁。

![深色中文边缘胶囊](readme-assets/edge-capsule.png)

### 任务栏组件

通过右键菜单选择“显示位置 → 任务栏”，组件会自动停靠在通知区域旁边。

![深色中文任务栏组件](readme-assets/taskbar-widget.png)

### 设置

设置会立即生效并自动保存，包括透明度、开机启动、套餐、主题和语言。

![深色中文设置面板](readme-assets/settings-panel.png)

## 使用方法

1. 确保 Codex 已登录目标 ChatGPT 账户，并存在 `%CODEX_HOME%\auth.json`；未设置 `CODEX_HOME` 时使用 `%USERPROFILE%\.codex\auth.json`。
2. 运行 `ChatGPTUsageFloating.exe`。
3. 拖动窗口调整位置，或通过右键菜单切换显示模式和打开设置。
4. 若窗口已隐藏，双击系统托盘中的“ChatGPT 用量”图标恢复。

程序只允许一个实例运行。需要彻底关闭时，请使用托盘菜单中的“退出”。

## 状态说明

| 显示 | 含义 |
| --- | --- |
| `5H 87%` | 5 小时额度剩余 87% |
| `5H ∞` | 当前没有 5 小时限制 |
| `7D 93%` | 1 周额度剩余 93% |
| `等待数据` | 正在进行首次在线读取 |
| `未登录` | 未找到有效登录信息 |
| `网络失败` | 无法连接 ChatGPT |
| `无法获取` | 接口响应不可用或无法识别 |

百分比和进度条表示剩余量，不是已使用量。

## 数据来源与隐私

程序使用 `auth.json` 中的访问令牌和账户 ID 请求：

```text
https://chatgpt.com/backend-api/wham/usage
```

只读取账户通用 `rate_limit`，不会使用模型独立额度代替主额度，也不会记录或持久化令牌、邮箱和会话内容。

## 系统要求

- Windows 10 或 Windows 11
- .NET Framework 4.8

## 从源码构建

安装 .NET SDK 和 .NET Framework 4.8 Developer Pack，在项目根目录运行：

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

发布文件位于：

```text
dist\ChatGPTUsageFloating\ChatGPTUsageFloating.exe
```

## 常见问题

- 显示“未登录”：确认 Codex 已登录，并检查对应的 `auth.json`。
- 显示“网络失败”或“无法获取”：检查网络；程序会每 10 秒自动重试。
- 显示 `∞`：表示当前没有 5 小时限制，属于正常状态。
- 窗口不见了：双击托盘图标恢复，或重启程序将窗口移回可见区域。
- 套餐只显示 Pro：在设置中按实际订阅选择 Pro 5x 或 Pro 20x。
