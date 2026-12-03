# FerriteLib.DevTools 使用指南

## 用 Headless 打开组件页

在解压的 **Offline 包根**启动 pwsh 7。需要 .NET 10 和显式提供的 **FerriteLib 0.9.x Neutral** 程序集。内置的 `tools.components` 不需要作者 DLL 或游戏安装。

```powershell
$neutral = (Resolve-Path '<Neutral DLL 所在目录>/FerriteLib.UiKit.dll').Path
Import-Module ./DevTools.Client.psm1
$c = Start-FerriteDevTools -ServerDll ./headless/FerriteLib.DevTools.Headless.dll `
    -FerriteLibDll $neutral -Page tools.components
try {
    (Invoke-FerriteDevTools $c tools/info).result
    (Invoke-FerriteDevTools $c workspace/read).result
} finally { Stop-FerriteDevTools $c }
```

首条响应显示产品、实际 FL 版本、模块及当前 Host；第二条读取同一页，不推进状态。直接用标准输入时等价启动命令为 `dotnet headless/FerriteLib.DevTools.Headless.dll --fl $neutral --page tools.components`。从源码构建见[依赖与包装](DEPENDENCIES.md)。

## 检查 Schema 2 页面声明

在保存 XML 后，从 Tools 源码根启动新 pwsh 7 进程。使用与开发候选相配的 Current09 中立程序集和候选自己的布局文件。命令只读文件，直接调用所选 DLL 的解析器，无需注册页面或打开窗口。

```powershell
$neutral = '<配对的 neutral/FerriteLib.UiKit.dll 路径>'
$layout = '<当前候选的 Layout.Schema2.xml 路径>'
pwsh -NoProfile -File ./scripts/check-layout.ps1 -FerriteLibNeutral $neutral -Layout $layout -Json
```

人类可省略 `-Json`。自动化读取 stdout 的 JSON 和进程退出码。报告给出实际 DLL 路径、API、模块 MVID、布局路径、页面 Source 和已检查的容器数量。

| 退出码 | 作者下一步 |
| --- | --- |
| 0 | 本次声明检查通过。涉及动态控件或交互时，继续在原 Host 验证。 |
| 1 | 按 diagnostics 的 location、message 和 fix 修改后重跑。布局解析失败时先处理首个结构错误。嵌入样式被 FL 丢弃的声明标为 warning，也返回 1。 |
| 2 | 核对输入路径、API 和中立载体。0.8 或缺少所需原生校验方法的 0.9 载体无法运行本检查。 |

例如，模板容器多写了 `Nonsense="1"`，`container.attributes` 会指出 `<Templates>/b-pack-target-row` 和未知属性名。移除该属性后重跑。若 Repeat 引用了拼错的模板名，`layout.parse` 会给出 Repeat 的声明路径和缺失模板名，按实际模板 Id 修正引用即可。

检查使用 FL 的 `UiLayoutManifest.ParseFile` 读取布局结构、身份、Repeat 模板引用及嵌入样式问题。对根和模板中的容器，用该 DLL 的 `UiDefinitionCompiler.ValidateAttributes` 校验属性名及值。属性检查每个容器保留首个错误；样式问题数受该版本 FL 自身上限约束。

widget 专用属性、消费者 C# 组合、绑定所有者以及布局后的几何、行身份和交互仍由真实 Host 验证。对于 Repeat 的项目绑定，在配对工作台打开对应页，提供含目标条目的业务样本，展开列表后按同一 Host 的子树读取完整 key，执行一次动作并读回原条目。可参考下方的有界读取步骤。

## 可选：打开作者提供的原生窗口

需要实际绘制时，使用含 `native17/` 的**本机 Offline 包**。从包根导入 `DevTools.Client.psm1`，将 `$native` 设为兼容的 FL RimWorld17 DLL、`$game` 设为 1.7 游戏根、`$provider` 设为作者提供的已编译 DLL、`$state` 设为新的独立状态目录。下面以可选的 UniversalSqueaker 完整设置窗为例；它要求具有对应能力的 WindowShell 构建。普通页面不需要此 provider 或窗壳。

```powershell
$env:TEMP = $state
$env:TMP = $state
$c = $null
$hostId = $null
try {
    $c = Start-FerriteDevTools `
        -ServerDll ./native17/FerriteLib.DevTools.Native17.dll `
        -FerriteLibDll $native `
        -Registration ($provider + '::UniversalSqueaker.Preview.UsSettingsWindowPreviewProvider') `
        -Page 'coahuilite.universalsqueaker/settings-window' `
        -GameRoot $game -StateDirectory $state `
        -Background -Attach -Writable -Stage `
        -TargetWidth 1920 -TargetHeight 1080 -UiScale 1 `
        -Language zh-Hans -Width 1320 -Height 900
    $selected = Invoke-FerriteDevTools $c workspace/state
    if ($selected.ContainsKey('error')) { throw $selected.error.message }
    $hostId = $selected.result.selectedHost
    Invoke-FerriteDevTools $c tools/info
    Invoke-FerriteDevTools $c targets/connect @{host=$hostId;access='ReadOnly'}
    Invoke-FerriteDevTools $c hosts/read @{host=$hostId}
    Invoke-FerriteDevTools $c stage/read
    # 继续检查／导出的语句放在这里；此示例结束就正常关闭自己的窗口。
} finally {
    if ($null -ne $c -and -not $c.Process.HasExited) {
        if ($null -ne $c.PendingRead -or $null -eq $hostId) {
            Write-Warning '保留 $c 和本会话；先 Receive／核实际Host，不能重放、猜Host或关闭stdin。'
        } else {
            $closed = Invoke-FerriteDevTools $c previews/close @{host=$hostId}
            if ($closed.ContainsKey('error')) {
                Write-Warning ('关闭未成功，保留 $c 供恢复：' + $closed.error.message)
            } else {
                $closed
                Invoke-FerriteDevTools $c hosts/read @{host=$hostId}       # NotFound
                Invoke-FerriteDevTools $c documents/status @{host=$hostId} # Unknown owned preview
                Invoke-FerriteDevTools $c targets/capture                  # 原连接 Closed
                $exit = Invoke-FerriteDevTools $c tools/disconnect
                if ($exit.ContainsKey('error')) {
                    Write-Warning ('退出未确认，保留 $c：' + $exit.error.message)
                } elseif ($c.Process.WaitForExit(10000)) {
                    $c.Process.ExitCode
                    $c.StandardError.Result # 原资源释放／引擎Dispose日志
                } else {
                    Write-Warning '进程尚未退出；保留 $c，核实际状态，不强杀或重建冒充释放。'
                }
            }
        }
    }
}
```

默认嵌入示例明确**不传 AuthorDirectory、Watch 或 Documents**。US 使用模块内完整 Schema2／inline Styles；该条件下没有作者文档服务，关闭前 `documents/*` 会报告无 owner。Tools 调用原 provider 的 `InitialSize(logicalTargetViewport)`，每次 native callback 只走一次原 `WindowShell.Draw`，不另造窗壳或业务树。

## Game17 包：游戏内开发工具

`FerriteLibDevTools/` 是开发 Mod 根，含 `About/About.xml`、`LoadFolders.xml` 和 `1.7/Assemblies/`。只在开发配置中启用，与兼容的 FerriteLib 一起加载。从 Mod 设置的 “Open DevTools · Ctrl+F8” 或 Ctrl+F8 打开检查器，关闭由游戏 Window 生命周期负责。普通玩家与其他 Mod 均无需安装 DevTools。Game17 DLL 不是脱机 ServerDll；公开包内没有 FL、游戏资源或离线宿主。

## 固定目标、观看、命中与导出

以下片段放在已打开连接的 `try` 内，`$hostId` 取本次实际选择，不沿用旧 Host 编号。

目标物理像素、请求／有效游戏 UI 与观看 Fit／1:1／pan 分开。工具区／桌面窗不占目标预算；分辨率列表是显示后端启动快照，不切显示模式。自定义正整数尺寸与有限正比例受当前游戏规则、GPU及工具资源限制，失败保原有效目标。

```powershell
Invoke-FerriteDevTools $c stage/configure @{width=2560;height=1440;uiScale=1.5}
Invoke-FerriteDevTools $c stage/view @{mode='OneToOne';panX=-200;panY=0}
Invoke-FerriteDevTools $c stage/read
Invoke-FerriteDevTools $c stage/export @{path=(Join-Path $state 'target.png');kind='Target'}
Invoke-FerriteDevTools $c stage/export-state
# Target完成后，另用全新路径请求kind='Inspection'。
```

Target 为目标原尺寸干净图，Inspection 为真实桌面／工具检查图，均保 source 元数据；等待终态，不覆盖。显式窗壳构建只在 clean draw 内暂抑原选框与独立 Tools overlay，不清 selection；旧 page-only 无此能力时带描边导出仍明确 Unsupported。旧 `viewport/read/resize` 指桌面窗，`frame/export/state` 指 backbuffer，含义不改。

工具条“已采用”行显示实际像素、请求／有效UI；输入行是目标稿。`stage/configure` 立即采用；无稿同步，有稿保留。`stage/edit` 只编辑稿，`stage/apply` 与原“应用目标”共用动作；拒绝保原目标和稿。

`Get-FerriteDevToolsHit` 的 HostWindow 点是原逻辑 Host-window 坐标，Desktop 点是桌面 framebuffer 像素。后者只反算一次观看和有效UI，不再减 page／scroll。读取不连接、capture、选择、聚焦、采样或推进；Stale／NotSampled 不回退猜矩形。选择用独立 `Select-FerriteDevToolsHit`，操作仍按原 opaque 地址重新核资格。参数见随包 [PROTOCOL](PROTOCOL.md)。

人类检查器“读取树／子树”与 agent 读同一原 Host；金色边界取原 draw walk／clip。布局事实区分声明、prepare输入、解析值、上次arrangement及实际窗口框，不把读取当prepare。完整值和截断状态按需查看。

## 在当前目标里缩小读取范围

大页或Repeat列表里找不到控件时，先看原observation的`status`、`reason`和`truncated`。workspace的Notice与`hosts/read.feedback`保查询身份、实际预算及下一步；只有原reason为`no-live-host-with-identity`才说明该Host缺席，其他NotFound不推测隐藏／移除。未列出也可能是预算截断或当前作用域不同。

以下沿用已打开的`$c`和本次实际`$hostId`，只读当前树，不导航或推进：

```powershell
$read = Invoke-FerriteDevTools $c hosts/read @{host=$hostId;maximumNodes=128}
if ($read.ContainsKey('error')) { throw $read.error.message }
[pscustomobject]$read.result.observation | Select-Object status,reason,truncated
$read.result.observation.nodes | ForEach-Object { [pscustomobject]$_ } | Select-Object key,path,kind
```

从返回行选择要看的父节点，把它的**完整key**赋给`$subtreeKey`，再缩小范围；不要手拼模板ID、Repeat行号或旧路径：

```powershell
Invoke-FerriteDevTools $c hosts/read @{host=$hostId;node=$subtreeKey;maximumNodes=512}
```

这仍是有界子树，512不是无限量，也不改变页面构造上限。`workspace/read`当前固定128，只接受可选node；需要显式预算用`hosts/read`。要列语义能力时，已有同Host连接上的`targets/capture`也接受node/预算，检查`targetsMayBeTruncated`，使用本次返回的opaque id；节点key不是操作地址。仅看树不必为了“更完整”而Capture。新Capture会替换旧未排队地址，不能拿旧ID再发新的Queue；已排队请求保原能力等待owner重核，不因后来Capture而改投。

隐藏面板不因读取而prepare；先用当前原导航动作显示，再发现新节点/能力。未知子树或点上无声明region不等于Host关闭；真的Closed/旧mount失效时不改投。更多frame也不证明所有binding已commit，不清Stale或无限等待；超时仍查原requestId。

若按几何定位点，先看fact来源：`last-arrangement/page-local`需要原owner当前window/祖先scroll变换才能成为HostWindow点；`completed-draw/window-logical`的pointer-region则已经在原命中空间。得到HostWindow点后不再减scroll，Desktop入口仅做一次观看反算。需要选中节点的真实窗口框，可显式选择后读workspace/state.highlight的原Window/Clip/Frame；这不是任意page-local转换服务，也不让纯HitTest自动选择。缺转换事实时不猜可见矩形；[协议](PROTOCOL.md#原坐标-topmost-读取与显式选择)保各自输入和来源。

## 原 owner 操作、作者事务与有限计量

业务动作先显式 `targets/connect {host,access='Operate'}`，再从当前 `targets/capture` 的真实能力选择地址，`requests/queue` 仅尝试一次，按同 requestId 读 `requests/result`。SetDraft 是局部稿，CommitEdit／CancelEdit 交原 editor；Queued不保证现在仍未执行，Handled仍须读实际模型、保存及运行发布结果。超时不取消动作，先 `Receive-FerriteDevTools`，再查原action requestId；transport id和US OperationId不是它。结果不可得时核实际业务，不换ID重放或改投另一目标。

跨 owner 作者观察需另行获权并在新会话显式传 AuthorDirectory／Watch。记录 PID／session／Host、descriptor、原文件／文档ID、有效修订和恢复／关闭入口后保持原连接；等待作者时不要执行一段自动finally提前关窗。显式传入自己获准观察的作者目录；只读观察不取得写权。文档ID为 `us.settings.author`；当前为 inline Styles，只有注册时实际存在 Styles.xml 才有可选 `us.settings.styles` 覆盖，新增／移走文件需重新注册。

坏XML／投影／style保last-good；兼容身份路径和kind保草稿／展开／滚动，移除或换kind退休状态，之后同key新mount不自动继承旧稿/capture/操作；跨实际关闭长稿由应用pending-edit或明确owner另持。仅窗口失焦不等于隐藏/失资格/丢native capture，不据此提交或取消业务；编辑器真实普通blur仍依原政策。watch仅对原capture作有限推迟，不是通用focus／IME屏障；手动reload立即执行，不暗提交草稿。C#变化须重建重启，unchanged reload或读文件不算真实采用。来源／模板行列、watch／拒绝与修订经原 documents 入口读回，工具不覆盖或回滚磁盘。

已注册原文档的 Native17 可显式 `documents/measure/start/read/stop {host}`。它量原 Pump／ReloadAll 同步 elapsed，包含内部 I/O、锁及调度等待，排除Tools整理、RPC、绘制及普通Host第二次Pump；按源／definition／watch epoch分组，Pending不是Quiet。未知CPU／prepare／GPU／GC／Kernel／FPS保null，RPC不作Kernel或FPS。历史数值只适用于记录它们的窗口与输入。FL现行语义和已采用未实施目标的正式路径见[合同定位](CAPABILITIES.md#fl09-合同与来源定位)，不以私有交接文件作为使用前提。

`stage/read` 的目标总调用、bake／等待与桌面合成，以及目标导出的读回／编码分别解释。历史 `desktopComposeCpuMs`／`exportCpuAndGpuWaitMs` 仍是同步 elapsed，不因字段含 Cpu 就成为独立 CPU 数据；字段范围见[协议](PROTOCOL.md#舞台计时字段的实际含义)。

## Attach、退出与异常恢复

`-Attach` 提供当前用户 named pipe，不开TCP／daemon。`Start-FerriteDevTools` 的上述例子已经持有stdio writer，不要再连接第二个写客户端。只有先由人类入口启动、没有其他外部writer时，agent才按新读descriptor核PID／session／profile／FL MVID，再 `Connect-FerriteDevTools -Writable`。每次重连重新发现，不保旧 opaque 地址。

pipe 的 `Stop-FerriteDevTools` 只detach，不关人类拥有的窗口。stdio 的 Stop／EOF 会结束自己启动的产品，这是旧合同，不是完整窗正常释放证据。正常owner流程用开头的 close／Closed读回／disconnect／退出与资源日志。关闭失败、待响应或原lease丢失时保留事实和恢复入口，不强杀或重建冒充同窗。

未连接的操作入口返回`-32006`并保所选Host及历史结果；先核`workspace/state.connection`，新连接须显式决定，不能用它恢复重播旧动作。`tools/info.selectedHostAvailability`区分构建入口、当前宿主与所选Host条件；embedded没有文档owner仍可正常使用，只是作者事务／文档计量不可用。

关闭RPC失败时读`workspace/state.previewClosures`：`unregistered=true`不等于`cleanupCompleted=true`。该有界结果保同Host、清理阶段及全部原因；独立安全清理已继续尝试，失败项交原owner处理，不重复Dispose或自动重建。

## 源码与包的目录

包根的 `source-files.txt` 列出 `source-form.zip` 内的路径。解压后可见 `Source/`、`docs/`、`scripts/`、`tools/` 及许可；源码客户端位于 `tools/DevTools.Client.psm1`，分发包客户端则位于包根。构建、包装和本机门禁见[依赖与包装](DEPENDENCIES.md)。
