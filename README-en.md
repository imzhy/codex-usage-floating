# ChatGPT Usage Floating Widget

[简体中文](README.md) | [English](README-en.md)

A lightweight Windows utility that refreshes the remaining ChatGPT `5H` and `7D` limits online every 10 seconds. It can run as a floating window, edge capsule, or taskbar widget.

> This is not an official OpenAI application. It uses an internal ChatGPT usage endpoint and reports errors directly instead of falling back to local or stale data.

## Features

- Shows `5H` and `7D` remaining percentages and reset times; `∞` means there is no 5-hour limit.
- Detects Plus / Pro plans, with manual Pro 5x and Pro 20x labels.
- Supports floating-window, edge-capsule, and taskbar presentations from one context menu.
- Supports Light, Dark, and automatic themes, plus Chinese and English interfaces.
- Includes opacity, startup, show/hide, and tray-exit controls.
- Ships as a single WinForms EXE with no third-party NuGet dependency.

## Interface

### Floating window

Shows the plan, both limits, progress bars, and reset countdowns in a draggable window.

![Dark English floating window](readme-assets/floating-window-en.png)

### Edge capsule

Docking to a screen edge collapses the window to `5H` and `7D`. Drag along the edge to reposition it or flick inward to unlock it.

![Dark English edge capsule](readme-assets/edge-capsule-en.png)

### Taskbar widget

Choose “Display position → Taskbar” from the context menu to place the compact widget beside the notification area.

![Dark English taskbar widget](readme-assets/taskbar-widget-en.png)

### Settings

Opacity, startup, plan label, theme, and language changes apply immediately and are saved automatically.

![Dark English settings panel](readme-assets/settings-panel-en.png)

## Usage

1. Make sure Codex is signed in with the target ChatGPT account and `%CODEX_HOME%\auth.json` exists. Without `CODEX_HOME`, the default is `%USERPROFILE%\.codex\auth.json`.
2. Run `ChatGPTUsageFloating.exe`.
3. Drag the window to position it, or use the context menu to switch display modes and open Settings.
4. If the display is hidden, double-click the “ChatGPT Usage” notification-area icon to restore it.

Only one instance can run. Use `Exit` from the tray menu to terminate the application completely.

## Status reference

| Display | Meaning |
| --- | --- |
| `5H 87%` | 87% remains in the 5-hour limit |
| `5H ∞` | There is currently no 5-hour limit |
| `7D 93%` | 93% remains in the weekly limit |
| `Waiting` | The first online request is running |
| `Sign in` | Valid sign-in information was not found |
| `Network` | ChatGPT could not be reached |
| `No data` | The response failed or could not be recognized |

Percentages and progress bars show the amount remaining, not the amount used.

## Data source and privacy

The application uses the access token and account ID from `auth.json` to request:

```text
https://chatgpt.com/backend-api/wham/usage
```

Only the account-level `rate_limit` is used. Model-specific limits are not substituted, and tokens, email addresses, and conversation content are not logged or persisted.

## System requirements

- Windows 10 or Windows 11
- .NET Framework 4.8

## Build from source

Install the .NET SDK and .NET Framework 4.8 Developer Pack, then run:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

The release executable is created at:

```text
dist\ChatGPTUsageFloating\ChatGPTUsageFloating.exe
```

## Troubleshooting

- “Sign in”: confirm Codex is signed in and check the matching `auth.json`.
- “Network” or “No data”: check the network; the application retries every 10 seconds.
- `∞`: there is currently no 5-hour limit; this is a normal state.
- Missing window: double-click the tray icon, or restart the application to recover an off-screen window.
- Plan badge only says Pro: select Pro 5x or Pro 20x in Settings to match the subscription.
