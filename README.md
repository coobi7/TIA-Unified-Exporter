# TIA Unified Faceplate Exporter (MVP)

一个只读的 C# 控制台工具：连接 TIA Portal V21 工程，枚举 WinCC Unified 设备、画面和 Faceplate Container，并导出接口集合到 Excel。

## MVP 范围

- 连接已打开的 TIA Portal 工程，或启动 TIA Portal 后打开指定的 `.ap21` 工程。
- 扫描每个 WinCC Unified HMI 设备下的全部画面和画面顶层 Faceplate Container。
- 导出每个面板实例的名称、类型、坐标和所有 `Interface` 条目。
- 生成无需安装 Office 的 `.xlsx` 文件（使用 ClosedXML）。
- 不写回、不保存、不编译 TIA 工程；Excel 导出后由用户审核。

`InterfaceAttributes` 是后续导入功能的唯一数据源：每行表示一个 `实例 + 接口名称`，包含稳定定位键 `InstanceKey` 和读取时的 `ValueType`。`Instances` 工作表提供同一数据的宽表视图，便于筛选与批量查看。

## 前置条件

1. Windows x64，已安装 **TIA Portal V21 + WinCC Unified**。
2. 已启用 TIA Portal Openness；首次连接运行中的 TIA Portal 时，在防火墙提示中允许此程序。
3. 安装 .NET Framework 4.8 Developer Pack 和 .NET SDK（用于首次编译）。
4. 运行程序的 Windows 用户应与 TIA Portal 使用相同权限级别（通常都为普通权限，或都以管理员运行）。

> V21 只能使用 `net48`，且必须使用 V21 的模块化 Openness 程序集。项目使用 Siemens 的 `Siemens.Collaboration.Net.TiaPortal.Packages.Openness` 引用包，从本机 V21 安装/注册表定位程序集；不会把 Siemens DLL 打包或复制到输出目录。

## 快速开始

### 方式 1：连接当前已打开的工程

1. 在 TIA Portal V21 打开目标项目。
2. 在本目录的 PowerShell 中运行：

```powershell
.\run-export.ps1 -Hmi "HMI_1" -Output "D:\Exports\faceplates.xlsx"
```

不指定 `-Hmi` 时导出项目中的全部 Unified HMI 设备。

若同时打开了多个 TIA 工程，先用以下方式查看进程并指定目标：

```powershell
Get-Process TIA* | Select-Object Id, ProcessName
.\run-export.ps1 -ProcessId 12345 -Output "D:\Exports\faceplates.xlsx"
```

### 方式 2：打开一个工程后导出

```powershell
.\run-export.ps1 -Project "D:\Projects\LineA\LineA.ap21" -Output "D:\Exports\faceplates.xlsx"
```

程序会启动带界面的 TIA Portal 并打开该工程。工程中的设备版本、HSP 和可选包必须与本机安装一致。

## 直接运行 EXE

```powershell
dotnet build .\src\TiaUnifiedFaceplateExporter\TiaUnifiedFaceplateExporter.csproj -c Release
.\src\TiaUnifiedFaceplateExporter\bin\Release\net48\TiaUnifiedFaceplateExporter.exe --help
```

常用参数：

```text
--project <path>       打开一个 .ap21 工程
--process-id <pid>     附加到指定 TIA Portal 进程
--hmi <device-name>    仅导出指定 HMI 设备
--output <path>        输出 .xlsx 文件
```

如果 V21 安装在非默认位置且注册表不可读，可在启动前指定：

```powershell
$env:TIA_PORTAL_V21_PUBLIC_API = 'E:\Siemens\Automation\Portal V21\PublicAPI\V21\net48'
.\run-export.ps1 -Output 'D:\Exports\faceplates.xlsx'
```

## Excel 输出

| 工作表 | 用途 |
| --- | --- |
| `ExportInfo` | 导出版本、项目和只读边界。 |
| `Instances` | 一个面板实例一行；接口作为动态列，例如 `Interface::ActuatorName`。 |
| `InterfaceAttributes` | 一个接口条目一行；后续批量导入的规范数据表。 |

对于 `ActuatorName`、`WorkName`、`HomeName`、`Left_Right` 等静态字符串，值会在 `Instances` 和 `InterfaceAttributes` 中同时出现。

## 后续导入设计

`src/TiaUnifiedFaceplateExporter/Import/ImportContracts.cs` 已预留变更预览和写入器接口，但当前没有任何写入实现。下一阶段应按以下顺序增加：

1. 读取并验证 `InterfaceAttributes`，按 `InstanceKey + InterfaceName` 定位对象。
2. 与工程当前值进行差异比较，只生成预览，不写入。
3. 在用户确认、项目备份完成后才调用 `HmiFaceplateContainer.Interface[...] .Value`。
4. 将成功、跳过、冲突和失败项目写入独立的审计日志。

## 目录

```text
src/TiaUnifiedFaceplateExporter/
  TiaUnifiedFaceplateExporter.csproj
  Program.cs
  Tia/                 # TIA Portal 连接和 Unified 扫描
  Export/              # ClosedXML Excel 输出
  Import/              # 后续写回的只读契约
  Infrastructure/      # V21 Siemens 程序集定位
run-export.ps1         # 日常执行入口
```

## 官方依据

- [TIA Portal Openness V21 migration and .NET 4.8 requirement](https://docs.tia.siemens.cloud/r/en-us/v21/readme-tia-portal-openness/major-changes-for-long-term-stability-in-tia-portal-openness-v21)
- [Accessing `HmiSoftware` for a Unified device](https://docs.tia.siemens.cloud/r/en-us/v21/functions-for-accessing-the-data-of-an-hmi-unified-device/hmisoftware/description-hmisoftware/description-hmisoftware)
- [Enumerating Faceplate Container objects](https://docs.tia.siemens.cloud/r/en-us/v21/functions-for-accessing-the-data-of-an-hmi-unified-device/hmisoftware/screens/screenitems/controls/faceplate-container/description-faceplatecontainer)
- [Faceplate Container `Interface` composition](https://docs.tia.siemens.cloud/r/en-us/v21/functions-for-accessing-the-data-of-an-hmi-unified-device/hmisoftware/screens/screenitems/controls/faceplate-container/accessing-faceplate-container-properties)
