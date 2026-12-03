# 迁移到 FerriteLib.DevTools

从源码重新构建项目，或使用同一版本的完整工具包。四个程序集和命名空间现在以 `FerriteLib.DevTools` 开头；上游程序集仍叫 `FerriteLib.UiKit.dll`。直接引用工具接口的作者项目须更新引用和命名空间后重新编译。按 FL 接口注册的页面保留原注册参数，不必为内置组件页另配 provider。

- **脚本客户端**：从源码的 `tools/DevTools.Client.psm1` 或解压工具包的根目录导入模块。启动、发现、连接、收发和停止命令使用 `FerriteDevTools` 名词。新客户端应连接新宿主生成的 descriptor，不沿用旧会话或不透明操作地址。
- **构建**：`Current09` 是唯一 profile，也是默认值。Headless 使用显式的 FL 0.9.x Neutral DLL；Native17 和 Game17 使用对应 RimWorld17 DLL。可选能力按各自接口版本启用。
- **游戏内**：Mod 目录为 `FerriteLibDevTools`，packageId 为 `coahuilite.ferritelib.devtools`。开发配置中按新 ID 启用，正常玩家配置不需要它；上游 `coahuilite.ferritelib` 保持独立。
- **打包**：分别构建 Offline 或 Game17。`stage-tools` 在本仓 `dist/` 下的新目录生成本机包，`pack-release.mjs` 从干净的公开构建输入生成分发包。保留已有不可覆盖的产物；不要在旧包上拼装新程序集。

[使用指南](USE.md)给出包根启动示例，[构建说明](DEPENDENCIES.md)列出每种宿主的实际输入。
