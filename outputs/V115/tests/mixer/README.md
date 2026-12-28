# V115 分轨混音复验

在 V115 目录下用 PowerShell 7 运行。先完成编译和订单测试，准备好 Mod/SolemnCreations.dll 与 tests/mix1.score、mix2.score、mix3.score。时序文件每行依次为秒数、样本名、增益、音高倍率、声像、轨道名，以空格或制表符分隔。声像从 −1 到 1，零居中。多条声音可在同一秒触发，按时间升序排列。末行仅写总秒数。

~~~powershell
./sound-test.ps1
./tests/mixer/render.ps1 -Speeds 3 -Modes normal -Stems
./tests/mixer/render.ps1 -Speeds 3 -Modes normal,busy -Isolated
~~~

第一行完整验证三档倍速。第二行单独渲染三倍速每条音轨。第三行把每次触发隔开 1.6 秒，便于辨认被相邻声音掩盖的细节。要单独重听一条音轨，可把第二行的 -Stems 换为 -Track 和时序文件中的轨道名。支持中英文轨道名。脚本允许用 -Root 指定版本目录、用 -OutputDirectory 另选输出目录。

## 读结果

- mix3-normal.wav 是三倍速整轮试听，mix3-normal-stem-*.wav 是保持相同时长、相同时间轴的独立音轨。它们经过游戏的建筑音效通道分开渲染，叠加后的结果可能受总线压缩和空间效果影响。请以直接混音为准。
- mix-report.tsv 列出整轮峰值、均方根、总时长及左右声道能量差。mix-stems-report.tsv 给出单轨结果。right_minus_left_dB 大于零表示右侧更响。
- mix3-normal-isolated.tsv 逐项记录原定触发时间、音轨、增益、音高、声像、峰值、最响 80 毫秒均方根和起音延迟。起音延迟从该次触发的首个混音缓冲块计算。
- verification.tsv 逐档统计时序行数、不同样本数、音轨数以及需要试听的偏轻或较晚响起的事件数量。持续声和渐强声可能产生提示。

## 测试边界

常规模式直接加载编译后的 DLL 和本机游戏 FMOD，通过 PrinterAudio 从 DLL 读取 48 kHz 单声道 PCM16 样本，按时序文件传入每个样本的声像。导出为 48 kHz 双声道，在离线模式完成。测试不启动游戏、不修改配置或存档。

normal 使用默认音量。busy 额外启用 35 名复制人、20 人移动、Pulse 为 0.5 以及对应倍速的混音快照。sfx0 和 master0 分别测试游戏音效或主音量为零。lifecycle 测试两台机器共用通道、暂停、恢复、停止与再次载入。-Probe 仅用测试噪声核验 FMOD 路由。这些测试不包含实际存档中的背景声、其他建筑或声道争用。
