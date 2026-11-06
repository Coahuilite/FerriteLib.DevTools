# 在同一页迭代真实 UI

完整本地包从 `Start-UiKitWorkbench.ps1` 启动。`workbench.json` 选择配对输入，`identity.json` 保存准确DLL/MVID及源；不要拼 moving build。

## 从源码生成本地包

在新 `ferritelib_uikit_tools` 根调用 `scripts/stage-tools.ps1`／`scripts/stage-workbench.ps1`，输出 `-StageDirectory "$PWD/dist/<新目录名>"`，其余配对参数见源码中的 `docs/DEPENDENCIES.md`。旧 demo 两入口只转发新实现，参数名、含义与传入值不改；合法输出位置已迁移，只接受新根 dist 下尚不存在目录。旧 demo/dist 明确拒绝，不静默改写，不放宽任意目录，已有 stage 不覆盖。旧固定包仍按自己的包内入口使用。

## 打开真实旧 US 页

使用已有 pwsh 7／.NET 10，以及本机准确 **1.7.5000 rev1275** 游戏资源。先把包内 `author/baseline/` 复制到自己的编辑目录，再启动：

```powershell
pwsh -NoProfile -File ./Start-UiKitWorkbench.ps1 -Profile Legacy08 `
  -GameRoot '<本机RimWorld根>' -StateDirectory '<独立运行目录>' `
  -AuthorDirectory '<自己的作者XML目录>' -Attach -Writable -Watch `
  -Language zh-Hans -Width 1320 -Height 900
```

Legacy08默认注册包内真实旧B行为页，使用原控件／绑定和仅内存的隔离Core数据。没有作者目录时明确使用embedded默认；watch需要显式目录。包内baseline/fixed保持不动，修改自己的副本。

`-Language en` 启动英文作者页；语言变化需重启。`-Background` 用隐藏窗口真实渲染，供后台导出；普通可见窗口由人直接操作。工具不安装模组、不启动游戏Bootstrap／World／Map，不读写真实Config／Saves，不分发游戏DLL／字体／shader。

窗口尺寸与主预览尺寸分别读回：默认右侧检查器占420 GUI单位，窄窗口不足720时临时收起。取消顶部“布局检查”可让原页占满窗口。宽窄变化复用同一个Host，不是重开另一页。

## 选节点、解释布局、改文件

1. 左侧持续绘制真实页面。右侧点“读取树”，选节点，金色边界来自原draw walk。
2. 看当前窗口框／clip，再看上次arrange尺寸、父级预算、XML声明、作者prepare输入和当前解析值。Padding按LTRB解释；Gap是UiKit间距，不引入CSS margin。
3. “读取子树”聚焦选中部分；“读取树”回整树。结果有预算和截断状态，不每帧dump整树。完整原始事实按需展开。
4. “来源…”显示实际文件／模板、行列、外置或embedded、有效修订、watch与拒绝原因。重复项定位原作者模板，不把运行期item后缀当磁盘Id。
5. 用原编辑器保存XML／inline Styles，点“重载作者”立即提交，或显式开watch。坏XML、投影或style留last-good；修复后再次保存／reload。工具不自动覆盖、回滚源文件或撤销Git。

兼容完整身份路径与相同kind保Session、展开、滚动与草稿；移除、换kind或改身份路径会退休相应状态。watch仅对原capture作有限推迟，不是通用focus／IME安全屏障；手动reload立即执行，不暗提交草稿。C#绑定／控件／逻辑／翻译实现变化要重建并重启，不支持C#热替换。

US可选独立 `Styles.xml` 若注册时存在，会覆盖inline Styles；首次添加／移走须重启注册，之后内容可热更新。包内详 `author/USE-zh.md`。

## 人先打开，agent再附着同一进程

上面的 `-Attach -Writable` 开当前用户命名管道，不开TCP或daemon。在另一 pwsh 中：

```powershell
Import-Module ./UiKitTools.Client.psm1
$d = Find-UiKitTools -StateDirectory '<同一个独立运行目录>'
# 明确选择所需profile/session，不能只取另一旧窗口的Host号。
$c = Connect-UiKitTools -Descriptor $d.descriptor -Writable
try {
  Invoke-UiKitTools $c tools/info
  Invoke-UiKitTools $c hosts/list
  Invoke-UiKitTools $c workspace/read
} finally { Stop-UiKitTools $c } # pipe只detach，不关人的窗口
```

每次重连重新读取descriptor，并核PID/session/profile/FL MVID；关闭记录不能连接。单一外部写客户端，stdio与pipe互斥写资格，人仍可直接操作。人改变选择可能使agent旧地址失效，重新发现／capture后再操作。

## 操作原控件并读回

```powershell
$s = Invoke-UiKitTools $c workspace/state
$hostId = $s.result.selectedHost
Invoke-UiKitTools $c targets/connect @{host=$hostId;access='Operate'}
$view = Invoke-UiKitTools $c targets/capture
$view.result.targets # 从实际能力挑选target，不把显示名称当地址
Invoke-UiKitTools $c requests/queue @{requestId='edit-1';target=$target.id;text='0.75'}
Invoke-UiKitTools $c requests/result @{requestId='edit-1'}
Invoke-UiKitTools $c targets/capture @{node=$target.node}
```

SetDraft只改本地稿；CommitEdit／CancelEdit通过原编辑owner。按钮、展开、typed选择、range与编辑按实际wrapper能力提供，不暴露裸业务setter。Handled只表示owner返回；模型接受、冲突和保存要看读回。超时先 `Receive-UiKitTools`，再查原requestId，不重发动作。

`owner/scroll` 将所选原Host的既有Scroll位置交原owner；`viewport/resize` 改同一原生窗口尺寸、不激活窗口；`viewport/read` 回实际窗口／主预览／sidebar尺寸。`previews/show` 与人类下拉框共用Workspace选择。

## 导出、断开与退出

```powershell
Invoke-UiKitTools $c frame/export @{path='<新的绝对路径>.png'}
Invoke-UiKitTools $c frame/state
```

只有真实backbuffer读回、PNG与`.source.json`落盘后才Completed；路径不覆盖。metadata保准确游戏／FL／profile／原Host pass及隐藏状态。读取不推进、截图不重建坐标renderer。

pipe `Stop-UiKitTools`仅断开；关闭窗口或显式 `tools/disconnect`才退出产品。原stdio入口保持：`Start-UiKitTools`启动的连接关闭stdin／EOF会退出自己的预览。

## 两个配置，一次只用一个代际

- **Legacy08**：真实旧核心，API `[0.8.0,0.9.0)`＋`uikit.offline-workbench.v1`明确维护能力；组合作者包时默认真实US页。
- **Current09**：保原 `[0.9.0,0.10.0)` 门，默认组件页；不能在同进程载入Legacy08 provider。

两配置的DLL／obj／输出隔离。普通玩家不需要Tools／Dev，旧FL默认net472／1.6入口及r6待验不变。0.8＋5000是**绘制参考**，不替代准确1.6字体、物理键鼠／IME、游戏Window及Pawn／录制／配置保存生命周期验收。

## headless、源码与有限成本

`-Backend Headless` 使用同一真实Core／provider／bindings，不启动游戏或GPU；显式 `owner/advance` 才推进。其文字extent为结构边界，不能验像素或FPS。完整入口同样穿透page／目录／watch／语言／宽度，未传page的原raw stdio启动合同保留。

源码在 `sources/`，按profile保FL源形、共用Tools源与作者源；输入和编译身份以同目录identity及根identity为准。构建用 `scripts/build-tools.ps1 -ToolsProfile Legacy08|Current09`，输出在`dist/build/<Configuration>/<Profile>/...`。

采样与整Host描边位于完整 `tools.workspace` 页，或用协议显式启动；选中框不要求全Host采样。`samples/start`最多32个观察到的完成pass；结束／停止／断开恢复自有仪器。`cost/read`只读作者原窗口可选sampler，缺失是Unsupported/null，不是假0。实际性能和未验边界见CAPABILITIES及随包本轮证据。
