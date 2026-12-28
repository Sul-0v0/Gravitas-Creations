#Requires -Version 7.0
<#
.SYNOPSIS
  离线运行庄严造物 Registry.Enabled 的 DLC 条件回归测试。只传入可信的本项目 Registry.cs。
.EXAMPLE
.EXAMPLE
  pwsh -NoProfile -File ./outputs/V115/tests/gate-tests/Test-DlcGate.ps1 -Source ./outputs/V115/Registry.cs
.DESCRIPTION
  当前仅保存 V115。加 -SaveReport 可在此脚本旁保存对应版本的结果。
  使用 PowerShell 内置 C# 编译器在内存中运行条件和桩，不加载游戏 DLL，不更改源码。
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string] $Source,
    [switch] $SaveReport
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Source
$utf8 = [Text.UTF8Encoding]::new($false, $true)
$bytes = [IO.File]::ReadAllBytes($file.FullName)
$text = $utf8.GetString($bytes)
$sha = [Security.Cryptography.SHA256]::Create()
try { $hash = [BitConverter]::ToString($sha.ComputeHash($bytes)).Replace('-', '') }
finally { $sha.Dispose() }

# 截取完整类首部，保留 Enabled 和其相邻常量、辅助方法。其余类依赖 Unity，不参与本测试。
$match = [regex]::Matches($text, '(?ms)^\s*static\s+class\s+Registry\s*\{.*?(?=^\s*internal\s+static\s+void\s+StringsForPrinter\s*\()')
if ($match.Count -ne 1 -or $match[0].Value -notmatch '\binternal\s+static\s+bool\s+Enabled\s*\{') {
    throw '无法唯一截取 Registry.Enabled，请核对源文件和类结构。'
}
$sourceClass = $match[0].Value + '}'
$fixture = @'
using System;
using System.Linq;
using System.Collections.Generic;
namespace __TEST_NAMESPACE__ {
    __SOURCE_CLASS__

    static class DlcManager {
        public const string VANILLA_ID = "";
        public const string EXPANSION1_ID = "EXPANSION1_ID";
        public const string DLC2_ID = "DLC2_ID", DLC3_ID = "DLC3_ID", DLC4_ID = "DLC4_ID", DLC5_ID = "DLC5_ID";
        public const string COSMETIC1_ID = "COSMETIC1_ID", COSMETIC2_ID = "COSMETIC2_ID";
        public static bool Active;
        public static HashSet<string> Owned;
        public static List<string> Released;
        public static int ActiveReads, ListReads;
        public static List<string> Calls = new List<string>();
        public static bool IsExpansion1Active() { ActiveReads++; return Active; }
        public static List<string> RELEASED_VERSIONS { get { ListReads++; return Released; } }
        public static bool IsContentOwned(string id) { Calls.Add(id); return Owned.Contains(id); }
    }
    public static class GateHarness {
        private static readonly string[] Ids = {
            "EXPANSION1_ID","DLC2_ID","DLC3_ID","DLC4_ID","DLC5_ID","COSMETIC1_ID","COSMETIC2_ID"
        };
        private static readonly List<string> Lines = new List<string>();
        private static int count, failures, allowed, queries, cosmeticQueries;
        private static string Show(IEnumerable<string> ids) {
            return String.Join(", ", ids.Select(s => s == null ? "<null>" : s == "" ? "<空>" : s));
        }
        private static void Case(string label, bool active, string[] released, string[] owned,
                                 bool expected, string[] expectedCalls, bool log=false) {
            DlcManager.Owned = new HashSet<string>(owned, StringComparer.Ordinal);
            DlcManager.Active = active;
            DlcManager.Released = new List<string>(released);
            DlcManager.ActiveReads = DlcManager.ListReads = 0;
            DlcManager.Calls.Clear();
            count++;
            bool actual;
            try { actual = Registry.Enabled; }
            catch (Exception ex) {
                failures++;
                Lines.Add("失败 " + label + "  引发异常 " + ex.Message);
                return;
            }
            if (actual) allowed++;
            var calls = DlcManager.Calls;
            queries += calls.Count;
            cosmeticQueries += calls.Count(id => id == Ids[5] || id == Ids[6]);
            bool pass = actual == expected && DlcManager.ActiveReads == 1 &&
                        DlcManager.ListReads == (active ? 1 : 0) && calls.SequenceEqual(expectedCalls);
            if (!pass) failures++;
            if (log || (!pass && failures <= 12)) {
                Lines.Add((pass ? "通过 " : "失败 ") + label + "  实际" + (actual ? "允许" : "拦截")
                    + "  查询 [" + Show(calls) + "]" + (pass ? "" :
                    "  期望" + (expected ? "允许" : "拦截") + " [" + Show(expectedCalls) + "]"
                    + "  启用检查次数 " + DlcManager.ActiveReads + "  读取清单次数 " + DlcManager.ListReads));
            }
        }
        public static string Run(bool baseline) {
            var none = new string[0];
            // 位 0 至 4 对应扩展与四个内容包，位 5、6 对应两个装扮包。
            int required = baseline ? 127 : 31;
            int[][] orders = { new[]{0,1,2,3,4,5,6}, new[]{6,2,5,0,4,3,1} };
            for (int layout=0; layout<orders.Length; layout++) {
                var order = orders[layout];
                var released = order.Select(i => Ids[i]).ToList();
                released.Insert(0, "");
                if (layout == 1) { released.Insert(1,null); released.Insert(5,""); }
                for (int state=0; state<2; state++) {
                    bool active = state == 1;
                    for (int mask=0; mask<128; mask++) {
                        var owned = Ids.Where((id,i) => (mask & (1 << i)) != 0).ToArray();
                        bool expected = active && ((mask & required) == required);
                        var planned = new List<string>();
                        if (active) foreach (int i in order) {
                            int bit = 1 << i;
                            if ((required & bit) == 0) continue;
                            planned.Add(Ids[i]);
                            if ((mask & bit) == 0) break;
                        }
                        var missing = Ids.Except(owned).ToArray();
                        bool log = layout == 0 && (missing.Length == 0 ||
                            (active && (missing.Length == 1 || mask == 31 || mask == 117)));
                        string label = (layout == 0 ? "常规顺序" : "交错顺序") + (active ? " 启用" : " 停用") +
                            (missing.Length == 0 ? " 全部拥有" : " 缺少 " + Show(missing));
                        Case(label, active, released.ToArray(), owned, expected, planned.ToArray(), log);
                    }
                }
            }
            Case("基础游戏占位 null 与空串", true, new[]{null,"",null}, none, true, none, true);
            Case("无已列出内容", true, none, none, true, none, true);
            Case("只有装扮包且均未拥有", true, new[]{Ids[5],Ids[6]}, none, !baseline,
                baseline ? new[]{Ids[5]} : none, true);
            // 这些是假想的新 ID 或近似名称，不能按前缀、忽略大小写或固定旧内容包列表来跳过。
            foreach (string future in new[]{"DLC6_ID","FUTURE_CONTENT_ID","COSMETIC3_ID",
                                            "COSMETIC1_ID_EXTRA","cosmetic2_id","COSMETIC2_ID "," "}) {
                var released = Ids.Concat(new[]{future}).ToArray();
                var calls = Ids.Take(baseline ? 7 : 5).Concat(new[]{future}).ToArray();
                Case("未知 ID 未拥有 ["+future+"]", true, released, Ids, false, calls, true);
                Case("未知 ID 已拥有 ["+future+"]", true, released, released, true, calls, true);
            }
            if (!baseline && cosmeticQueries != 0) failures++;
            Lines.Insert(0,"用例 " + count + "，失败 " + failures + "，允许 " + allowed + "，拦截 " + (count-allowed) +
                "，所有权查询 " + queries + "，其中装扮包查询 " + cosmeticQueries + "。");
            Lines.Insert(1,"覆盖两种发行顺序 × 两种扩展启用状态 × 128 种所有权组合，另有 17 项边界用例。下列为代表性记录。");
            string result = String.Join(Environment.NewLine, Lines);
            if (failures != 0) throw new Exception(result);
            return result;
        }
    }
}
'@
# 每次编译独立命名空间，允许同一会话多次执行。
$fixture = $fixture.Replace('__TEST_NAMESPACE__', 'DlcGate_' + [Guid]::NewGuid().ToString('N')).Replace('__SOURCE_CLASS__', $sourceClass)
$types = Add-Type -TypeDefinition $fixture -Language CSharp -PassThru
$harness = $types | Where-Object Name -CEQ 'GateHarness'
$version = 'V115'
$report = @(
    "$version  Registry.Enabled 离线回归"
    "Registry.cs SHA-256  $hash"
    $harness::Run($false)
)
if ($SaveReport) { [IO.File]::WriteAllLines((Join-Path $PSScriptRoot "$version.results.txt"), [string[]]$report, $utf8) }
$report
