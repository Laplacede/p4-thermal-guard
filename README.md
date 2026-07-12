# P4 Thermal Guard

一个轻量的 Windows 托盘工具，用于监控 NVIDIA Tesla P4 温度并在过热时提醒用户。

## 功能

- 每隔数秒通过 NVIDIA 官方 `nvidia-smi` 读取温度
- 系统托盘显示当前温度与状态
- 可拖动、始终置顶的紧凑温度浮窗
- 警告、危险和紧急三级提醒
- 恢复温度迟滞，避免阈值附近反复通知
- 可限制危险提醒频率
- 本地 JSON 配置及运行时重新加载
- 单实例运行和安全退出

程序不会联网、上传数据、控制风扇、自动关机或要求管理员权限。

## 系统要求

- Windows 10 或 Windows 11（x64）
- NVIDIA 驱动及可用的 `nvidia-smi.exe`
- .NET 10 Desktop Runtime
- NVIDIA Tesla P4

## 构建和运行

需要安装 .NET 10 SDK：

```powershell
dotnet build -c Release
dotnet run -c Release
```

发布依赖本机运行时的版本：

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o publish
```

## 使用

启动后，程序仅显示托盘图标和温度浮窗。按住浮窗左键可以拖动位置。右键托盘图标可以：

- 立即检测
- 显示或隐藏浮窗
- 开启或关闭开机自启动
- 测试警报
- 打开配置目录
- 重新加载配置
- 退出

## 配置

首次启动后，配置文件生成于：

```text
%LOCALAPPDATA%\P4ThermalGuard\config.json
```

默认阈值：

- 75°C：警告
- 84°C：危险
- 88°C：紧急
- 降至 70°C：恢复正常

`overlayOpacity` 控制整个浮窗的不透明度，范围为 `10`–`100`。修改文件后，在托盘菜单点击“重新加载配置”即可应用。

## 隐私与安全

- 不包含网络请求、遥测、自动更新或崩溃上传
- 不通过 PowerShell 或 `cmd.exe` 启动监控命令
- 使用固定参数直接执行 `nvidia-smi.exe`
- 子进程设有 5 秒超时
- 所有配置仅保存在本机

## 注意

Tesla P4 是被动散热显卡，需要可靠的机箱风道。本工具只负责监控和提醒，不能替代正常散热，也不会尝试触发显卡的硬件关断温度保护。
