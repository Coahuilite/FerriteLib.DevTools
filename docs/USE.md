# 独立工具包与完整工作台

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

## 从源码打开 US 声音包完整设置窗

在相邻的 Tools 和 UniversalSqueaker 源码目录中修改页面后，可以从“语音 → 语音包 → 查看目标”检查真实行的状态。作者项目编入当前 US 的布局、绑定和翻译，并提供一个内存声音包，分别用于 Human 和 Human / Sanguophage。数据只在本次 Host 会话中保留。

从 Tools 根目录使用 pwsh 7。先将 `$neutral`、`$native`、`$game` 设为实际绝对路径，分别指向支持 WindowShell 的 Current09 Neutral DLL、配对的 Native17 FL DLL 和对应的本机 1.7 图形资源目录。于 rev1195 验证的目标图为 1600×1000、UI 比例 1。

```powershell
$out = "$PWD/dist/us-settings-window"
pwsh -NoProfile -File ./scripts/build-tools.ps1 -Product Offline -WindowShell `
    -FerriteLibNeutral $neutral -FerriteLibNative $native -RimWorld17Dir $game -OutputDirectory $out
if ($LASTEXITCODE) { throw 'Tools 构建失败' }
dotnet build ../UniversalSqueaker/Source/UniversalSqueaker.WindowPreview -c Release "-p:FerriteLibArtifactPath=$neutral"
if ($LASTEXITCODE) { throw 'US 窗口构建失败' }
$provider = (Resolve-Path ../UniversalSqueaker/dist/window-preview/UniversalSqueaker.WindowPreview.dll).Path
$state = (New-Item -ItemType Directory -Path "$out/session-$([guid]::NewGuid())").FullName
$env:TEMP = $state
$env:TMP = $state
dotnet "$out/Release/Current09/native17/FerriteLib.UiKit.Tools.Native17.dll" `
    --game $game --fl $native --state $state --attach --writable --stage --language zh-Hans `
    --registration ($provider + '::UniversalSqueaker.Preview.UsSettingsWindowPreviewProvider') `
    --page coahuilite.universalsqueaker/settings-window --target-width 1600 --target-height 1000 --width 1280 --height 900
```

目标详情里分别开关两行，观察另一行保持原值；进入异种的行为页，应显示完整父子身份并可返回原包。自动化可用同次构建的 Headless、Neutral DLL、同一作者程序集中的 `UsSettingsPreviewProvider` 和页面 `coahuilite.universalsqueaker/settings-page` 读取状态。每次排队后推进 owner，按原 requestId 取终态，再捕获同一行的值。

## 打开工具包或工作台

先确认手中的包，入口不能互换：

| 内容 | 入口与用途 |
|---|---|
| 公开 Offline：根有 `headless/` 与 `identity.json` | 用实际随包的 Headless DLL，显式传配对的 neutral 载体 |
| 本机 fixed Offline：可另有 `native17/` 与 `checks/` | 依包内记录与配对输入使用；旧 US r6／FL v3 完整窗口见本机段 |
| 独立 Game17：根有 `FerriteLibUiKitTools/` | 游戏内开发工具伴随包，不是脱机可执行宿主；见“Game17 包” |
| 完整 workbench：根同时有 `Start-UiKitWorkbench.ps1`、`workbench.json` | 启动器按 manifest 的 profile 选依赖；见末尾“完整 workbench 与历史固定组合” |

两个独立包的源码归档都是根部 `source-form.zip`，其中有 `docs/USE.md`。它们不提供根部 workbench 启动器、manifest 或 `sources/` 目录。

当前源文档含 2026-11-08 事后规格／协议对账及有界子树用法；r15 双包及归档仍是冻结版本，未随本次改写。r13 原运行、r14 用法修复、r15 源账／包装及 PM 已核收范围、用户待验统一见[能力表](CAPABILITIES.md#证据与使用入口)。已有 fixed 包的默认命令及旧入口条件保持。

## 公开 Offline：以 Headless 打开组件页

解压公开 Offline ZIP，进入同时包含 `headless/` 和 `identity.json` 的包根。需要 .NET 10 与匹配 `identity.json` 中 profile 和 ToolsCompatibility 的外置 neutral DLL。

```text
dotnet headless/FerriteLib.UiKit.Tools.Headless.dll --fl "<fixed-neutral.dll>"
```

此入口使用 stdio JSON-RPC。使用随包 `UiKitTools.Client.psm1` 时，在 pwsh 7 中把同一个 DLL 路径传给 `-ServerDll`，把 neutral DLL 传给 `-FerriteLibDll`。公开包没有 native17、游戏资源或本机输入记录；Headless 只覆盖结构和状态，不用于验证真实绘制。

## 本机 fixed Offline：打开 US r6 正式完整窗口

在 **pwsh 7 交互会话**中进入含下述输入记录与 native17 的旧本机 fixed Offline 包根；不要在 Game17 包根、源码仓库根或解压后的源码根执行本段。需要已有 .NET 10，以及可用的本机 RimWorld 1.7 GUI／字体／shader 资源。

该本机 fixed 包内的 `checks/US-r6-FL-v3.inputs.json` 已填写成功调用所用的真实 FL v3 native17 DLL、US r6 WindowPreview DLL、本机 GameRoot、独立 state 根及模块身份。下面直接读取该记录，无需手拼依赖路径；它只服务于这个文档示例，不增加产品启动器或自动载体协商。跨机使用时，先替换记录中的外置路径／state 根，选同一套匹配依赖并核身份。Tools 包不包含 FL、US、游戏 DLL、字体或 shader。

```powershell
$packageRoot = (Get-Location).Path
Import-Module (Join-Path $packageRoot 'UiKitTools.Client.psm1')
$local = Get-Content (Join-Path $packageRoot 'checks/US-r6-FL-v3.inputs.json') -Raw |
    ConvertFrom-Json
$state = Join-Path $local.stateRoot ('preview-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $state -Force | Out-Null
$env:TEMP = $state
$env:TMP = $state
$c = $null
$hostId = $null
try {
    $c = Start-UiKitTools `
        -ServerDll (Join-Path $packageRoot 'native17/FerriteLib.UiKit.Tools.Native17.dll') `
        -FerriteLibDll $local.flNativeDll `
        -Registration ($local.usProviderDll + '::UniversalSqueaker.Preview.UsSettingsWindowPreviewProvider') `
        -Page 'coahuilite.universalsqueaker/settings-window' `
        -GameRoot $local.gameRoot -StateDirectory $state `
        -Background -Attach -Writable -Stage `
        -TargetWidth 1920 -TargetHeight 1080 -UiScale 1 `
        -Language zh-Hans -Width 1320 -Height 900
    $selected = Invoke-UiKitTools $c workspace/state
    if ($selected.ContainsKey('error')) { throw $selected.error.message }
    $hostId = $selected.result.selectedHost
    Invoke-UiKitTools $c tools/info
    Invoke-UiKitTools $c targets/connect @{host=$hostId;access='ReadOnly'}
    Invoke-UiKitTools $c hosts/read @{host=$hostId}
    Invoke-UiKitTools $c stage/read
    # 继续检查／导出的语句放在这里；此示例结束就正常关闭自己的窗口。
} finally {
    if ($null -ne $c -and -not $c.Process.HasExited) {
        if ($null -ne $c.PendingRead -or $null -eq $hostId) {
            Write-Warning '保留 $c 和本会话；先 Receive／核实际Host，不能重放、猜Host或关闭stdin。'
        } else {
            $closed = Invoke-UiKitTools $c previews/close @{host=$hostId}
            if ($closed.ContainsKey('error')) {
                Write-Warning ('关闭未成功，保留 $c 供恢复：' + $closed.error.message)
            } else {
                $closed
                Invoke-UiKitTools $c hosts/read @{host=$hostId}       # NotFound
                Invoke-UiKitTools $c documents/status @{host=$hostId} # Unknown owned preview
                Invoke-UiKitTools $c targets/capture                  # 原连接 Closed
                $exit = Invoke-UiKitTools $c tools/disconnect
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

`tools/info` 的 Tools／FL／provider MVID 应与 `identity.json` 和本机输入记录对应。新 Native 跟随当前 1.7 实际接口，保 FL API／能力和实际模块防错配；1.7.5000 rev1275 是本轮运行身份，不是新包的小构建号上限。一次进程不混 FL neutral/native、不同代际或 v1/v2/v3/p2/p5，也不混第二 US provider 或 US 游戏 DLL。

上述参数来自 r13 已成功的默认嵌入完整窗及打包入口，关闭顺序来自同一原 owner 的真实释放记录。准确路径在随包输入记录的 `successfulRuntimeEvidence`：原 `USE-PAIR.md`、`composition.json`、`embedded-transcript.json`、`embedded-default-close.json`、打包入口与最终关闭记录均保原身份。本次文档包装不代表新运行。

## Game17 包：游戏内开发工具伴随产品

此包的 mod 根是 `FerriteLibUiKitTools/`，其下有 `About/About.xml`、`LoadFolders.xml` 和 `1.7/Assemblies/`；Tools Core 与 Game17 DLL 的真实 MVID 在包根 `identity.json`。根部客户端／文档供参考，**没有 native17/headless 可执行目录，不能拿 Game17 DLL 当 ServerDll 启动**。

现有游戏内入口为 Mod 设置中的 “Open UiKit Tools · Ctrl+F8” 或 Ctrl+F8，依原游戏 Window 生命周期关闭。About 声明独立 FerriteLib 0.9 依赖；实际还须满足本构建的 StatusRevision、WindowShell／selection／coordinate 能力及相容游戏依赖。FL carrier-v3 是配对参考／运行载体，不是完整可安装 mod；不能把脱机 provider 或另一目标 DLL 混入游戏加载集。

以往 Game17 fixed 证据只覆盖构建与包装；实际游戏运行与物理输入另验。US 游戏包始终独立交付；旧本机 fixed 才有 `checks/US-r6-FL-v3.inputs.json` 记录其位置和 DLL 身份。不要用 US 游戏 DLL 替换离线 WindowPreview provider。

## 当前配对与旧调用条件

| 模块 | 本轮准确 MVID |
|---|---|
| Offline Core | b26b370c-decf-42fc-876b-f64d6b88991d |
| Native17 Server | 3792f10f-6614-43ad-802c-dce6f2fcb091 |
| Headless Server | 4cf4dbb1-0a53-49df-9ef9-c1c32229552e |
| Game17 Core／Game17 | 3fdeb6f8-98a3-4807-b091-cf3beef0944c ／ 90038cfa-5942-40d0-b635-3eff0b6fa60a |
| FL v3 neutral／native17 | 5ea548d4-5a81-4650-97d5-e1225442f1b6 ／ 76ae2e76-4b33-406d-853e-977a7f4fd44c |
| US r6 provider／游戏 DLL | db8e5a70-b391-4e61-8c77-dfc318c49fb4 ／ 3800638c-00f3-4737-ac3b-d83149d4bae7 |

Current09 保 `[0.9.0,0.10.0)` 和 StatusRevision 条件。本轮显式 WindowShell／selection／CoordinateHitTest 构建消费各自 v1 能力，US r6 另显式启用预算测量。只有新增 point 读取要求当前完整 draw，不把它或预算前提加给旧页面／操作。

Legacy08 保 `[0.8.0,0.9.0)`、`uikit.offline-workbench.v1` 维护能力及 StatusRevision；不是任意历史 0.8。原三参 Register、Register(UiPreviewContext) 和 Tools provider ABI 保留。准确 1.6 的宿主、字体／UI缩放、物理输入／IME、游戏生命周期均按原未验边界保留，1.7 绘制参考不代签它们。

## 固定目标、观看、命中与导出

以下片段放在已打开连接的 `try` 内，`$hostId` 取本次实际选择，不沿用旧 Host 编号。

目标物理像素、请求／有效游戏 UI 与观看 Fit／1:1／pan 分开。工具区／桌面窗不占目标预算；分辨率列表是显示后端启动快照，不切显示模式。自定义正整数尺寸与有限正比例受当前游戏规则、GPU及工具资源限制，失败保原有效目标。

```powershell
Invoke-UiKitTools $c stage/configure @{width=2560;height=1440;uiScale=1.5}
Invoke-UiKitTools $c stage/view @{mode='OneToOne';panX=-200;panY=0}
Invoke-UiKitTools $c stage/read
Invoke-UiKitTools $c stage/export @{path=(Join-Path $state 'target.png');kind='Target'}
Invoke-UiKitTools $c stage/export-state
# Target完成后，另用全新路径请求kind='Inspection'。
```

Target 为目标原尺寸干净图，Inspection 为真实桌面／工具检查图，均保 source 元数据；等待终态，不覆盖。显式窗壳构建只在 clean draw 内暂抑原选框与独立 Tools overlay，不清 selection；旧 page-only 无此能力时带描边导出仍明确 Unsupported。旧 `viewport/read/resize` 指桌面窗，`frame/export/state` 指 backbuffer，含义不改。

工具条“已采用”行显示实际像素、请求／有效UI；输入行是目标稿。`stage/configure` 立即采用；无稿同步，有稿保留。`stage/edit` 只编辑稿，`stage/apply` 与原“应用目标”共用动作；拒绝保原目标和稿。

`Get-UiKitToolsHit` 的 HostWindow 点是原逻辑 Host-window 坐标，Desktop 点是桌面 framebuffer 像素。后者只反算一次观看和有效UI，不再减 page／scroll。读取不连接、capture、选择、聚焦、采样或推进；Stale／NotSampled 不回退猜矩形。选择用独立 `Select-UiKitToolsHit`，操作仍按原 opaque 地址重新核资格。参数见随包 [PROTOCOL](PROTOCOL.md)。

人类检查器“读取树／子树”与 agent 读同一原 Host；金色边界取原 draw walk／clip。布局事实区分声明、prepare输入、解析值、上次arrangement及实际窗口框，不把读取当prepare。完整值和截断状态按需查看。

## 在当前目标里缩小读取范围

大页或Repeat列表里找不到控件时，先看原observation的`status`、`reason`和`truncated`。workspace的Notice与`hosts/read.feedback`保查询身份、实际预算及下一步；只有原reason为`no-live-host-with-identity`才说明该Host缺席，其他NotFound不推测隐藏／移除。未列出也可能是预算截断或当前作用域不同。

以下沿用已打开的`$c`和本次实际`$hostId`，只读当前树，不导航或推进：

```powershell
$read = Invoke-UiKitTools $c hosts/read @{host=$hostId;maximumNodes=128}
if ($read.ContainsKey('error')) { throw $read.error.message }
[pscustomobject]$read.result.observation | Select-Object status,reason,truncated
$read.result.observation.nodes | ForEach-Object { [pscustomobject]$_ } | Select-Object key,path,kind
```

从返回行选择要看的父节点，把它的**完整key**赋给`$subtreeKey`，再缩小范围；不要手拼模板ID、Repeat行号或旧路径：

```powershell
Invoke-UiKitTools $c hosts/read @{host=$hostId;node=$subtreeKey;maximumNodes=512}
```

这仍是有界子树，512不是无限量，也不改变页面构造上限。`workspace/read`当前固定128，只接受可选node；需要显式预算用`hosts/read`。要列语义能力时，已有同Host连接上的`targets/capture`也接受node/预算，检查`targetsMayBeTruncated`，使用本次返回的opaque id；节点key不是操作地址。仅看树不必为了“更完整”而Capture。新Capture会替换旧未排队地址，不能拿旧ID再发新的Queue；已排队请求保原能力等待owner重核，不因后来Capture而改投。

隐藏面板不因读取而prepare；先用当前原导航动作显示，再发现新节点/能力。未知子树或点上无声明region不等于Host关闭；真的Closed/旧mount失效时不改投。更多frame也不证明所有binding已commit，不清Stale或无限等待；超时仍查原requestId。

若按几何定位点，先看fact来源：`last-arrangement/page-local`需要原owner当前window/祖先scroll变换才能成为HostWindow点；`completed-draw/window-logical`的pointer-region则已经在原命中空间。得到HostWindow点后不再减scroll，Desktop入口仅做一次观看反算。需要选中节点的真实窗口框，可显式选择后读workspace/state.highlight的原Window/Clip/Frame；这不是任意page-local转换服务，也不让纯HitTest自动选择。缺转换事实时不猜可见矩形；[协议](PROTOCOL.md#原坐标-topmost-读取与显式选择)保各自输入和来源。

## 原 owner 操作、作者事务与有限计量

业务动作先显式 `targets/connect {host,access='Operate'}`，再从当前 `targets/capture` 的真实能力选择地址，`requests/queue` 仅尝试一次，按同 requestId 读 `requests/result`。SetDraft 是局部稿，CommitEdit／CancelEdit 交原 editor；Queued不保证现在仍未执行，Handled仍须读实际模型、保存及运行发布结果。超时不取消动作，先 `Receive-UiKitTools`，再查原action requestId；transport id和US OperationId不是它。结果不可得时核实际业务，不换ID重放或改投另一目标。

跨 owner 作者观察需另行获权并在新会话显式传 AuthorDirectory／Watch。记录 PID／session／Host、descriptor、原文件／文档ID、有效修订和恢复／关闭入口后保持原连接；等待作者时不要执行一段自动finally提前关窗。US 原作者路径在输入记录 `authorDirectory`，只读观察不取得写权。文档ID为 `us.settings.author`；当前为 inline Styles，只有注册时实际存在 Styles.xml 才有可选 `us.settings.styles` 覆盖，新增／移走文件需重新注册。

坏XML／投影／style保last-good；兼容身份路径和kind保草稿／展开／滚动，移除或换kind退休状态，之后同key新mount不自动继承旧稿/capture/操作；跨实际关闭长稿由应用pending-edit或明确owner另持。仅窗口失焦不等于隐藏/失资格/丢native capture，不据此提交或取消业务；编辑器真实普通blur仍依原政策。watch仅对原capture作有限推迟，不是通用focus／IME屏障；手动reload立即执行，不暗提交草稿。C#变化须重建重启，unchanged reload或读文件不算真实采用。来源／模板行列、watch／拒绝与修订经原 documents 入口读回，工具不覆盖或回滚磁盘。

已注册原文档的 Native17 可显式 `documents/measure/start/read/stop {host}`。它量原 Pump／ReloadAll 同步 elapsed，包含内部 I/O、锁及调度等待，排除Tools整理、RPC、绘制及普通Host第二次Pump；按源／definition／watch epoch分组，Pending不是Quiet。未知CPU／prepare／GPU／GC／Kernel／FPS保null，RPC不作Kernel或FPS。原始值与支持范围见配对输入记录所引r13；本次没有重跑计量。FL现行语义和已采用未实施目标的正式路径见[合同定位](CAPABILITIES.md#fl09-合同与来源定位)，不以私有交接文件作为使用前提。

`stage/read` 的目标总调用、bake／等待与桌面合成，以及目标导出的读回／编码分别解释。历史 `desktopComposeCpuMs`／`exportCpuAndGpuWaitMs` 仍是同步 elapsed，不因字段含 Cpu 就成为独立 CPU 数据；字段范围见[协议](PROTOCOL.md#舞台计时字段的实际含义)。

## Attach、退出与异常恢复

`-Attach` 提供当前用户 named pipe，不开TCP／daemon。`Start-UiKitTools` 的上述例子已经持有stdio writer，不要再连接第二个写客户端。只有先由人类入口启动、没有其他外部writer时，agent才按新读descriptor核PID／session／profile／FL MVID，再 `Connect-UiKitTools -Writable`。每次重连重新发现，不保旧 opaque 地址。

pipe 的 `Stop-UiKitTools` 只detach，不关人类拥有的窗口。stdio 的 Stop／EOF 会结束自己启动的产品，这是旧合同，不是完整窗正常释放证据。正常owner流程用开头的 close／Closed读回／disconnect／退出与资源日志。关闭失败、待响应或原lease丢失时保留事实和恢复入口，不强杀或重建冒充同窗。

未连接的操作入口返回`-32006`并保所选Host及历史结果；先核`workspace/state.connection`，新连接须显式决定，不能用它恢复重播旧动作。`tools/info.selectedHostAvailability`区分构建入口、当前宿主与所选Host条件；embedded没有文档owner仍可正常使用，只是作者事务／文档计量不可用。

关闭RPC失败时读`workspace/state.previewClosures`：`unregistered=true`不等于`cleanupCompleted=true`。该有界结果保同Host、清理阶段及全部原因；独立安全清理已继续尝试，失败项交原owner处理，不重复Dispose或自动重建。

## 完整 workbench 与历史固定组合

以下只适用于根部**确实同时有** `Start-UiKitWorkbench.ps1` 和 `workbench.json` 的完整工作台，不能从两个独立包根运行。启动器读取 manifest 的 profile、server／carrier相对路径、注册和defaultPage；不是通用US r6自动配对器。

已保留的历史完整 workbench 布局包括 `Legacy08/`、`Current09/`、`author/provider/`、`author/baseline/` 及 `sources/`。其 Legacy08 默认是 `coahuilite.universalsqueaker/behavior`，另注册诊断标记 provider；Current09 默认 `tools.components`。旧固定manifest及其准确DLL／资源条件保持，不替换为本轮v3。部分旧桥明确绑定1.7.5000 rev1275／四模块MVID，该条件只属于对应旧固定输入，不是新Native的支持上限。

```powershell
# 仅在实际完整workbench根执行；保该包manifest与原匹配资源条件。
pwsh -NoProfile -File ./Start-UiKitWorkbench.ps1 -Profile Legacy08 `
  -GameRoot '<该旧固定包匹配的本机游戏根>' -StateDirectory '<全新独立运行目录>' `
  -AuthorDirectory '<自己可编辑的旧作者目录>' -Attach -Writable -Watch `
  -Language zh-Hans -Width 1320 -Height 900
```

此历史例先从该完整包的 author/baseline 复制到自己的编辑目录；fixed与baseline保持只读。无作者目录按该包embedded合同，Watch须显式目录；英文 `-Language en` 需重启。旧FL默认net472／1.6入口与未验条件不变。

### 旧 US09 p2 整页与 carrier-v1 完整窗

这些是历史教程，不是本轮独立包默认新组合。使用各自冻结Tools／US DLL及真实启动参数，结束仍经该原owner正常关闭。

- **p2 page-only**：US WindowPreview MVID `94fc0903-631b-4441-9671-0e33a92a0a4d`，类型 `UniversalSqueaker.Preview.UsSettingsPreviewProvider`，Page `coahuilite.universalsqueaker/settings-page`；只配原 Current09 p2 的 page构建与native17载体，不与p5区域／游戏包混载。显式 AuthorDirectory／Watch 才接原 Layout.Schema2.xml 事务。它没有正式窗壳，不能用当前r6/v3 DLL替换冒称同输入。
- **r2完整窗／carrier-v1**：US MVID `e7ad44e8-2cee-4aa1-9687-ecc11867800d`，类型 `UsSettingsWindowPreviewProvider`，Page `coahuilite.universalsqueaker/settings-window`；使用当时显式窗壳Tools，FL neutral `3296291a-1928-4510-bd2d-6430b8903953`／native17 `324e438b-ef3f-4213-b52f-2dcf2c012693`。旧 InitialSize／单次Shell.Draw、原文档与寿命条件保留，不当作r6/v3证据。


两段只在各自匹配的独立历史工具包中二选一启动新进程，不在同进程切换载体：

```powershell
# 历史p2整页：不是r6/v3示例。
$c = Start-UiKitTools -ServerDll '<当时p2页面Tools包>/native17/FerriteLib.UiKit.Tools.Native17.dll' `
  -FerriteLibDll '<原Current09 p2>/native17/FerriteLib.UiKit.dll' `
  -Registration '<94fc0903整页DLL>::UniversalSqueaker.Preview.UsSettingsPreviewProvider' `
  -Page 'coahuilite.universalsqueaker/settings-page' `
  -AuthorDirectory '<获权的US09原作者目录>' -GameRoot '<该固定输入匹配的本机1.7根>' `
  -StateDirectory '<全新独立state>' -Background -Writable -Watch -Stage
```

```powershell
# 历史r2完整窗：只用当时carrier-v1与显式窗壳Tools。
$c = Start-UiKitTools -ServerDll '<当时窗壳Tools包>/native17/FerriteLib.UiKit.Tools.Native17.dll' `
  -FerriteLibDll '<carrier-v1>/native17/FerriteLib.UiKit.dll' `
  -Registration '<e7ad44e8完整DLL>::UniversalSqueaker.Preview.UsSettingsWindowPreviewProvider' `
  -Page 'coahuilite.universalsqueaker/settings-window' `
  -AuthorDirectory '<获权的US09原作者目录>' -GameRoot '<该固定输入匹配的本机1.7根>' `
  -StateDirectory '<全新独立state>' -Background -Attach -Writable -Watch `
  -Stage -TargetWidth 1920 -TargetHeight 1080 -UiScale 1
```

这两段保原注册／参数条件，交互观察放在同一有主连接，结束按前述原owner关闭流程；跨owner作者等待阶段先保留窗口，不运行自动关闭段。

原三参 Register、Context注册与旧region/provider条件继续有效；新DLL含其他注册时也只载一份US程序集。完整workbench的作者说明只有其实际 `author/USE-zh.md` 存在时才适用；独立包没有该路径。

## 源码、包装与证据位置

独立包用 `source-form.zip`，解压后是 `Source/`、`docs/USE.md`、脚本／项目／许可等实际源；根 `source-files.txt` 列清单。根 USE 与归档内docs/USE来自同一源码文档。源码仓库的当前文档是 `docs/USE.md`，客户端在 `tools/UiKitTools.Client.psm1`，不是仓库根；运行公开示例需要进入解压后的公开 Offline 包根。

完整workbench才用其 `sources/Tools-source.zip`、`sources/<Profile>/FerriteLib-source.zip`、`sources/Author-source.zip` 及各自identity。两种布局不能混称。本机 fixed 的 identity 可记录制作来源和外置路径；公开 identity 不携带这些路径。

从源码构建／包装的参数详见归档中的 `docs/DEPENDENCIES.md`；源码仓库可读同一文件。`pack-release.mjs` 从公开构建生成 Offline／Game17 ZIP；`stage-tools.ps1` 与 `stage-tools.mjs` 分别生产本机 fixed Offline／Game17，`stage-workbench.ps1` 与 `stage-workbench.mjs` 才生产完整本机 workbench，StageDirectory只接受本Tools根dist下新目录，不覆盖fixed。文档修订可用既有stage入口从未变构建目录包装，无需重建DLL；`-CheckDirectory` 携带本机示例输入记录到包内checks。本轮GUIDE／identity／输入记录列准确DLL和原r13证据；源码中的构建默认输出仍为 `dist/build/<Configuration>/<Profile>/`，显式输出根按实际参数。

Headless用 `headless/FerriteLib.UiKit.Tools.Headless.dll` 配同目标neutral载体，显式owner/advance才推进；文字extent为结构边界，不能验字形、像素或FPS。`-Backend Headless` 只属于完整workbench启动器参数，独立客户端选ServerDll，不传这个参数。准确1.6、物理键鼠／IME与真实游戏运行保持各自未验。
