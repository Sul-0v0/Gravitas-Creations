# 庄严造物 | Gravitas Creations

> 经鉴定，该设备制造的所有古董均生产于今天。

[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3864638903) · [下载 / Download v1.2.2](https://github.com/Sul-0v0/Gravitas-Creations/releases/download/v1.2.2/SolemnCreations-v1.2.2.zip) · [所有版本](https://github.com/Sul-0v0/Gravitas-Creations/releases) · [更新日志](CHANGELOG.md) · [SHA-256 校验](docs/SHA256SUMS.txt)

《缺氧》建筑模组。把两只办公马克杯交给**非正式制造机**，换一件指定藏品。原件留在展台上。

从 v1.2 起，纯本体玩家无需购买任何 DLC 即可使用制造机。启用《眼冒金星！》时，作为原料的两只办公马克杯都要先分析去壳。

## 语言 / Language

v1.2.2 在模组选项第一行新增「语言 / Language」。默认「跟随游戏」，中文游戏显示简体中文，其他语言显示英文。也可以单独选「简体中文」或「English」。点击「好的」并重启游戏后生效，原有音量和收藏条件会保留。原版物品、通用按钮和其他模组仍跟随游戏语言。

**English is available from v1.2.2.** Open **Mods → Gravitas Creations → Options**. The first setting is **语言 / Language**. Choose **Follow Game**, **简体中文** or **English**, click **OK** and restart the game. Follow Game uses English unless the game is in Chinese. This setting only affects Gravitas Creations.

**Manual installation** — Close the game and extract `SolemnCreations-v1.2.2.zip` to `Documents/Klei/OxygenNotIncluded/mods/Local`. Check that `Local/SolemnCreations/mod.yaml` exists. Enable one copy of the mod and restart.

The **Unofficial Fabricator** makes a copy of an artifact or keepsake using two Office Mugs. In the base game, research **Introductory Rocketry**. In **Spaced Out!**, research **Durable Life Support** and analyze each mug at an **Artifact Analysis Station** first. Look under **Operations** and assign a Duplicant with **Aesthetic Design**.

## 研究与藏品

| 游戏模式 | 解锁研究 | 在「操作」分类中找 | 工艺品默认开放条件 |
| --- | --- | --- | --- |
| 本体 | 火箭入门 | 虚拟天象仪旁 | 本存档已发现 |
| 启用《眼冒金星！》 | 持久生命维持 | 工艺品分析站旁 | 本存档已分析 |

纪念品在两种模式下均默认要求已发现。纯本体最多可复刻 27 种工艺品和 6 种纪念品，内容齐全时最多 32 种和 9 种。实际可选项取决于存档内容与进度。办公马克杯只作原料，本体的火箭返航时有机会带回。

## 马克杯的分析奖励

启用《眼冒金星！》后，两只办公马克杯都要先送到工艺品分析站去壳。分析过同类杯子只代表你见过它，每只新拿到的带壳杯仍有自己的分析奖励。制造机会等待两只已去壳的杯子，关闭收藏要求也不会消耗带壳杯。纯本体直接使用办公马克杯。

## 开第一单

1. 订阅工坊或将 `SolemnCreations-v1.2.2.zip` 解压到文档下的 `Klei/OxygenNotIncluded/mods/Local`。检查 `SolemnCreations/mod.yaml` 所在层级，只启用一个来源。切换本体与扩展后，在对应模式的模组列表中确认已经勾选「庄严造物」。
2. 按上表完成研究。准备 4 × 3 格空间、1,200 千克精炼金属和 1,600 W 供电。
3. 排入配方，安排学会「美学设计」的复制人操作。本体请允许该复制人承担艺术工作。可在模组选项调整藏品解锁条件和音量，修改后重启游戏。关闭收藏限制仍只显示当前存档支持的物品。

## 可选的列表封面

v1.2.1 随包附带 41 件藏品的静态合影，工坊主图保留原有动图。同时启用《庄严造物》和 [Mod List Previews](https://steamcommunity.com/sharedfiles/filedetails/?id=3794018361) 并重启游戏，即可在模组列表中看到合影。只订阅工坊版、未启用《庄严造物》时，预览插件 1.5.1 仍可能显示灰块。详见[兼容修复](https://github.com/canisminor1990/oni-mods/pull/7)。

## 沙盒试机

在沙盒模式里打开「生成器」，把分类列表拉到底，点办公马克杯图标「工艺品/纪念品」。可以生成两只办公马克杯和一件想复刻的藏品。只有当前存档启用的内容会出现。没启用水生星时，即使关掉两项收藏条件，制造机和这个分类里也都没有雪景球。

v1.2 使用的模组程序已在构建 766861 的独立沙盒中实测。七项 DLC 全关时，分类显示 33 件藏品和办公马克杯，可直接用两只杯子打印茶壶。全开时，分类显示 41 件藏品和办公马克杯，雪景球、茶壶、飞机模型都成功打印。只有一只杯子去壳时，配方面板显示可用 1 只，订单等待第二只去壳杯。

## 继续开发

v1.2.1 在内部构建 V118 基础上增加了[预览兼容逻辑](outputs/V115/PreviewCompatibility.cs)和[静态封面](outputs/V115/Mod/preview.png)。静态 ID 保持 SolemnCreations，最低构建 763796，Mod API 2。沿用原有的建筑 ID、配方 ID 和存档字段。开发目录继续使用 `outputs/V115` 路径，重建输出在新目录的 `outputs/V118`。详见[模式与配方测试](outputs/V115/tests/gate-tests/README.md)。

| 工作 | 从这里开始 |
| --- | --- |
| 配方、解锁与排单 | [候选池](outputs/V115/Catalog.cs) · [配方](outputs/V115/Recipes.cs) · [沙盒](outputs/V115/SandboxCollection.cs) · [设置](outputs/V115/PrinterOptions.cs) · [中英文文案](outputs/V115/ModText.cs) |
| 机身与动作 | [绘图](work/art/body/art.cjs) · [运行状态](outputs/V115/Printer.cs) · [停机惯性](outputs/V115/ReelMotion.cs) · [落地回弹](outputs/V115/ProductReveal.cs) |
| 音效 | [58 个游戏音效](outputs/V115/audio) · [播放调度](outputs/V115/PrinterSounds.cs) · [FMOD 接入](outputs/V115/PrinterAudio.cs) |

### 重建与回归

Windows x64、PowerShell 7、Node.js（定稿使用 24.22.3）、.NET Framework 4.x 和本机游戏文件。PLib 的[许可](outputs/V115/Mod/PLib-LICENSE.txt)随库保留。在仓库根目录运行，按本机位置修改路径。

~~~powershell
$game = 'E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data'
./独立重建.ps1 -GameData $game
~~~

脚本在仓库旁新建工作副本并打包，不安装、不启动游戏。默认复用已烘焙的材料盘。重新绘制时可用 -ResvgModule 指定 [清单](材料盘复验.json) 中的 resvg-js 2.6.2 Windows x64 模块。重新编译可能改变 DLL 与 ZIP 的哈希。

只做条件测试无需游戏。常规重建已包含资源、排单、材料盘和条件测试。-Full 会与 V115 的画面和混音比对，需将 V115-Studio.zip 和 SolemnCreations-V115.zip 两份原包放入仓库下的 release 目录。

~~~powershell
./outputs/V115/tests/gate-tests/Test-DlcGate.ps1 -Source ./outputs/V115/Registry.cs
# 作者附加验证：./独立重建.ps1 -GameData $game -Full
~~~

重建脚本使用 [V115 定稿指纹](outputs/V115/tests/v115-integrity.json) 和 [V118 变更文件指纹](outputs/V115/tests/v118-changes.json)。全部 71 个内嵌动画与音效资源仍以 V115 为准。开发新版时可在重建副本的 outputs/V118 下修改源码，用 ./build.ps1 编译，再运行 ./test-orders.ps1 与 ./test-reel.ps1。
