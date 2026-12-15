# FCG · 云海信使 / Sky Relay

这是独立的 Unity 6000.4.0f1 工程，使用原生 C# 和 uGUI，不需要 ROM 或模拟器。首款游戏有两关：风铃港、云顶航线。

## 试玩

1. 用 Unity Hub 打开本目录 `FCG`，选择菜单 `FCG > Open Sky Relay`，或打开 `Assets/Scenes/SkyRelay.unity`。
2. 在 Game 视图选横屏比例，点击 Play。点击「开始游戏」或按 Enter。
3. 向右穿越浮岛，收集晶石并避开巡逻机。经过橙色邮箱会激活关内复活点。在终点大邮箱旁落地即可通关，不要求集齐晶石。

| 操作 | 键盘 | 触控 |
| --- | --- | --- |
| 移动 | ← / → 或 A / D | 左侧方向键 |
| 跳跃、二段跳 | 空格、↑ 或 K | 右侧 A，再按一次二段跳 |
| 脉冲连发 | 按住 J | 按住 B |
| 暂停、继续 | Esc 或 P | 右上角暂停、继续游戏 |

## iOS Simulator（Apple Silicon）

在 Unity 中切换到 iOS，选择 `FCG > Export iOS Simulator`。用 Xcode 打开 `Builds/iOSSimulator/Unity-iPhone.xcodeproj`，选择 `Unity-iPhone` scheme 和一个 iPhone 模拟器，按 `⌘R` 运行。该入口使用 ARM64 Simulator SDK，导出后恢复原 SDK 和架构设置，不覆盖真机工程。

## iPhone 真机

本地导出位置：`Builds/iOS/Unity-iPhone.xcodeproj`。用 Xcode 打开，在 Unity-iPhone target 的 Signing & Capabilities 中选自己的 Team，必要时更换唯一 Bundle Identifier。选择已连接的 iPhone 后 Run。默认目标为 iOS 15.0 及以上，支持两个横屏方向。

重新导出：Unity 安装 iOS Build Support，切换 Build Profiles 到 iOS，然后选择 `FCG > Export iOS Device`。导出使用 DeviceSDK 和 IL2CPP。`Builds/` 是可重新生成的本地产物，修改游戏逻辑或资源应在 `Assets/` 下进行。

## 关卡与验证

- `Assets/SkyRelay/Levels/`：两份关卡 JSON，坐标原点在左上，Y 轴向下，单位为逻辑像素。最后一个平台是终点。
- `Assets/SkyRelay/Art/`：像素图集和对应的帧位置。使用 Point 采样，关闭 mipmaps 和纹理压缩。
- `Assets/SkyRelay/Code/`：关卡模拟、画面、输入和音效。
- `FCG > Check routes`：以固定时间步模拟移动、跳跃及连发，验证两条路线可满血到达终点，并检查二段跳、复活点激活、坠落失败和通关后冻结。它不替代真机触控及性能测试。
