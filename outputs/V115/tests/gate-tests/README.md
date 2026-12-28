# 庄严造物 DLC 条件回归

使用 PowerShell 7 在仓库根目录运行下列命令。测试只需本目录的脚本和相应的 `Registry.cs`，不加载游戏或模组 DLL。脚本会在内存中编译指定源文件里的 `Registry` 类首部，请只传入可信源码。省略 `-SaveReport` 即只显示结果。

```powershell
pwsh -NoProfile -File ./outputs/V115/tests/gate-tests/Test-DlcGate.ps1 -Source ./outputs/V115/Registry.cs -SaveReport
```

## 本机程序集依据

只读检查了 `Assembly-CSharp-firstpass.dll` 的 .NET 元数据和 `DlcManager` 静态初始化方法，程序集 SHA-256 为 `1D90137AFE1B61BA2C195FF53B0FB622AD6DBBF5615D24BCC775A3D2A7772154`。

- `VANILLA_ID` 值为空字符串。扩展包与四个内容包的 ID 为 `EXPANSION1_ID`、`DLC2_ID`、`DLC3_ID`、`DLC4_ID`、`DLC5_ID`。
- `COSMETIC1_ID` 对应 Neutronium Cosmetics Pack，`COSMETIC2_ID` 对应 Classic Critter Cosmetics Pack。两个常量的值与字段名相同，均出现在 `DLC_PACKS` 的装扮包条目中。
- `RELEASED_VERSIONS` 的返回类型为 `List<string>`。测试使用可变清单模拟不同顺序和新增包，未读取玩家账户或真实购买状态。

## 校验方法

V115 测试 529 项。矩阵由 128 种所有权组合、两种扩展启用状态、两种发行顺序组成。另有 17 项边界用例，包含空清单、空字符串和 null、仅装扮包、未来 ID 和装扮包近似名称。每一项同时核对返回值、启用状态检查次数、已发行清单读取次数、所有权查询顺序及短路位置。V115 对两个指定装扮包必须是零次所有权查询。

另对测试工具进行过临时样本自测。精确排除两个装扮包的样本通过。保留旧条件、全放行、仅跳过一个装扮包、跳过全部同前缀 ID、先查询装扮包再跳过、忽略扩展启用状态、误跳过 DLC5、删除空值过滤共八个错误样本均被拦截。临时样本已清理。
