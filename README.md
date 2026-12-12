# JSAB iOS / iPad 适配（Open Shapes & Beats）

Just Shapes & Beats 是 Berzerk Studio 的 Unity 商业游戏，1.5.52 起改成 IL2CPP，**没有公开源码，也没有 iOS / Android 版**。
这个仓库放的是开源复刻版 [Open Shapes & Beats](https://github.com/the-palo/open-shapes-and-beats) 的 **iOS / iPad 触屏适配**：虚拟摇杆、DASH 键、返回键、菜单虚拟方向键，外加一键导出 Xcode 工程的编辑器脚本。

- 上游工程：Unity **6000.0.41f1**，265 个 C# 脚本
- 完整可打开工程（含美术音乐资源，解压约 250 MB）体积超出 GitHub API 单次提交限制，请下这个 zip：
  <https://aka.doubaocdn.com/s/UgkZvkVNXb>
- 本仓库只存**代码改动**，clone 上游后一条命令即可打上

## 改了什么

| 文件 | 改动 |
| --- | --- |
| `Assets/Scripts/Common/OSB_TouchControls.cs` | **新增**。纯代码生成触屏 UI：左摇杆（半径 150）、右下 DASH、左上 `←` 返回、菜单底部 `▲▼◀▶ ⏎ ⎋` 六个虚拟键；按 `Screen.safeArea` 处理刘海/圆角；静态接口 `Move / ConsumeDash() / ConsumeBack() / Press() / WasPressed() / SetGameplay()` |
| `Assets/Editor/OSB_iOSBuild.cs` | **新增**。菜单 `OSB ▸ iOS`：① 一键配置（iPad Only、iOS 13、横屏、IL2CPP + Metal、Bundle ID）② 导出 Xcode 工程到 `Builds/iOS` |
| `Assets/Scripts/Level/OSB_Player.cs` | 摇杆优先于键盘 WASD；冲刺同时接受 `ConsumeDash()`；`OnEnable / OnDisable` 控制菜单虚拟键显隐 |
| `Assets/Scripts/Level/OSB_MainLevelManager.cs` | Esc 拆成键盘 Esc 和触屏返回键；触屏返回直接退出关卡（原版 Esc 会弹需要按 Enter 确认的通知，触屏确认不了） |
| `Assets/Scripts/UI/LogicEventToKey.cs` | `Update()` 同时接受虚拟键，否则菜单点不动 |

## 用法一：直接下完整工程（最省事）

1. 下载 <https://aka.doubaocdn.com/s/UgkZvkVNXb> 并解压
2. Unity Hub 装 **6000.0.41f1**，用 Hub 打开解压出来的目录
3. 跳到下面的「出包」

## 用法二：clone 上游 + 打补丁

```bash
git clone --depth 1 https://github.com/the-palo/open-shapes-and-beats.git
python3 apply_patch.py open-shapes-and-beats     # 默认目录名不传也行
```

脚本会改 3 个文件、拷入 2 个新文件，最后打印后续步骤。**重复执行是安全的**，已打过的改动会自动跳过。

## 出包（必须 Mac + Xcode，Windows 出不了 iOS）

1. `Project Settings ▸ Player ▸ Active Input Handling` 必须是 **Both** 或 **Input Manager (Old)**；选成 New 会让 `Input.GetKey` 和触摸一起失效
2. 菜单 `OSB ▸ iOS ▸ ① 一键配置 + 切换平台`，等 Unity 切换到 iOS 平台
3. 菜单 `OSB ▸ iOS ▸ ② 构建 Xcode 工程`，产物在 `Builds/iOS`
4. Xcode 打开 `Builds/iOS/Unity-iPhone.xcodeproj`，Bundle Identifier 改成自己的（脚本默认 `com.gamesharp.openshapesandbeats`）、选好签名 Team、连 iPad 直接 Run；要装到别的机器就 Archive 出 ipa

## 操作

- 关卡内：左摇杆移动（可八向），右下蓝色圆 `DASH` 冲刺，左上 `←` 退出关卡
- 菜单内：底部六键 `▲ ▼ ◀ ▶ ⏎ ⎋` 分别当方向键、回车、Esc 用

## 已知限制（实话）

- 改动是静态写出来的，**没有在 Unity 编辑器里实际编译验证过**（本机没有 Unity / macOS）。首次打开若报错，最可能是上游版本里字段名不一致，按报错改一行即可
- 没有手柄支持；关卡结算时的粒子动画在 iPad 上可能掉帧，建议把 Quality 调低
- 上游美术和音乐版权归原作者，仅供学习，别商用

## 授权

补丁代码沿用上游仓库的许可，详见上游仓库的 `LICENSE`。
