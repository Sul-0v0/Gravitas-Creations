# 庄严造物 | Gravitas Creations

> 经鉴定，该设备制造的所有古董均生产于今天。

[Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3864638903) · [V115 玩家安装包](https://github.com/Sul-0v0/Gravitas-Creations/releases/download/v0.115.0/SolemnCreations-V115.zip) · [SHA-256 校验](docs/SHA256SUMS.txt)

《缺氧》建筑模组。把两只办公马克杯交给**非正式制造机**，换一件指定藏品。原件留在展台上。默认可选已分析的工艺品和已发现的纪念品，共有 32 种工艺品和 9 种纪念品候选。

## 开第一单

1. 订阅工坊，或从 Release 取 SolemnCreations-V115.zip，解压到文档下的 Klei/OxygenNotIncluded/mods/Local。检查 SolemnCreations/mod.yaml 所在层级，只启用一个来源。
2. 完成「持久生命维持」研究，在「操作」分类里找到工艺品分析站旁的制造机。准备 4 × 3 格空间、1,200 千克精炼金属和 1,600 W 供电。
3. 排入配方，安排有工艺品分析能力的复制人操作。可在模组选项调整藏品解锁条件和音量，修改后重启游戏。

## 继续开发

游戏内部版本 0.115.0，静态 ID 保持 SolemnCreations。最低构建 763796，Mod API 2。V115 在游戏构建 766861 上要求启用《眼冒金星！》，检查其余四个内容包的所有权，跳过两个装扮包。以后新增内容以 [Registry.cs](outputs/V115/Registry.cs) 的实际判断为准。

| 工作 | 从这里开始 |
| --- | --- |
| 配方、解锁与排单 | [候选池](outputs/V115/Catalog.cs) · [配方](outputs/V115/Recipes.cs) · [设置](outputs/V115/PrinterOptions.cs) |
| 机身与动作 | [绘图](work/art/body/art.cjs) · [运行状态](outputs/V115/Printer.cs) · [停机惯性](outputs/V115/ReelMotion.cs) · [落地回弹](outputs/V115/ProductReveal.cs) |
| 音效 | [58 个游戏音效](outputs/V115/audio) · [播放调度](outputs/V115/PrinterSounds.cs) · [FMOD 接入](outputs/V115/PrinterAudio.cs) |

### 重建与回归

Windows x64、PowerShell 7、Node.js（定稿使用 24.22.3）、.NET Framework 4.x 和本机游戏文件。PLib 的[许可](outputs/V115/Mod/PLib-LICENSE.txt)随库保留。在仓库根目录运行，按本机位置修改路径。

~~~powershell
$game = 'E:/Steam/steamapps/common/OxygenNotIncluded/OxygenNotIncluded_Data'
./独立重建.ps1 -GameData $game
~~~

脚本在仓库旁新建工作副本并打包，不安装、不启动游戏。默认复用已烘焙的材料盘。重新绘制时可用 -ResvgModule 指定 [清单](材料盘复验.json) 中的 resvg-js 2.6.2 Windows x64 模块。重新编译可能改变 DLL 与 ZIP 的哈希，正式安装用 Release 中的原包。

只做条件测试无需游戏。常规重建已包含资源、排单、材料盘和条件测试。-Full 仅供持有本地 V115-Studio.zip 动画与混音基准的作者使用，需将其和 Release 玩家包原样放入仓库下的 release 目录。

~~~powershell
./outputs/V115/tests/gate-tests/Test-DlcGate.ps1 -Source ./outputs/V115/Registry.cs
# 作者附加验证：./独立重建.ps1 -GameData $game -Full
~~~

重建脚本以 [V115 定稿指纹](outputs/V115/tests/v115-integrity.json) 为准。开发新版时可在重建副本的 outputs/V115 下修改源码，用 ./build.ps1 编译，再运行 ./test-orders.ps1 与 ./test-reel.ps1。保留 V115 指纹用于对照。
