# 记牌器

在弈仙牌的手牌与牌桌上显示官方牌库剩余数量，并提供只读查询 `cardcounter.remaining`。游戏尚未提供数据时隐藏角标。

## 使用

在弈仙牌 MOD 管理器中启用「记牌器」即可。自己的对局支持官方记牌器时，Mod 会启动游戏的计数组件，即使游戏设置里的记牌器选项处于关闭状态。停用 Mod 后，官方记牌器会按原游戏设置显示。

## 构建

1. 用 MOD 管理器配套的 `yx-patch refs --game <游戏目录> --out refs` 准备本机游戏 DLL。构建所需的 Unity 引用也放入 `refs/`。
2. 将 `YX_REFS` 指向 `refs/`，将 `YX_SDK_DIR` 指向含 `Yx.ModSdk.Core.dll` 和 `Yx.ModSdk.dll` 的管理器运行时目录（Windows 安装目录中的 `resources/runtime`）。
3. 运行 `dotnet build CardCounter.csproj -c Release`。产物为 `plugins/CardCounter.dll`。
4. 运行 `yx-patch check plugins/CardCounter.dll`，确认 0 error。

在加载器源码工作区构建时，也可以把本仓库放在 `mods/com.yx.cardcounter/`，使用工作区内的 SDK 项目引用。游戏引用和构建产物仅在本机使用。
