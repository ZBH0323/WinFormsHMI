# WinForms HMI 工业上位机系统 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a complete industrial WinForms HMI system with 4-layer architecture, 4 PLC drivers, SQLite persistence, alarm/production/user services, and comprehensive UI.

**Architecture:** Four-layer DDD-inspired architecture — Core (interfaces/models) → Communication (PLC drivers) + DataAccess (SQLite) → Business (services) → UI (WinForms). Dependency injection via Microsoft.Extensions.DI. All layers reference Core only.

**Tech Stack:** C# 12, .NET 8 (net8.0-windows), WinForms, HslCommunication, HslControls, SQLite (System.Data.SQLite), NLog.Extensions.Logging, LiveCharts.WinForms, EPPlus, xUnit, Moq, FlaUI

**Spec reference:** C:\xiangmu\winform.txt (complete requirements)

---

## File Map

### Solution & Project Files
- `WinFormsHMI.sln` — Solution file linking 6 projects
- `WinFormsHMI.Core/WinFormsHMI.Core.csproj` — Class library, net8.0
- `WinFormsHMI.Communication/WinFormsHMI.Communication.csproj` — net8.0-windows, refs HslCommunication + Core
- `WinFormsHMI.DataAccess/WinFormsHMI.DataAccess.csproj` — net8.0, refs System.Data.SQLite + Core
- `WinFormsHMI.Business/WinFormsHMI.Business.csproj` — net8.0, refs Core + Communication + DataAccess
- `WinFormsHMI.UI/WinFormsHMI.UI.csproj` — net8.0-windows, refs all above + HslControls + LiveCharts + NLog + EPPlus
- `WinFormsHMI.Tests/WinFormsHMI.Tests.csproj` — net8.0, refs all projects + xUnit + Moq + FlaUI

### Core Layer (WinFormsHMI.Core) — 8 files
- `Interfaces/IPlcCommunication.cs` — 9 methods + 2 events
- `Interfaces/IAlarmService.cs`
- `Interfaces/IDataRepository.cs` — generic CRUD
- `Interfaces/IUserService.cs`
- `Interfaces/IProductionService.cs`
- `Models/OperationResult.cs` — OperationResult + OperationResult<T>
- `Models/DeviceConfig.cs` — config POCOs
- `Models/UserModel.cs` + `AlarmModel.cs` + event args
- `Global/GlobalVariables.cs`

### Communication Layer (WinFormsHMI.Communication) — 6 files
- `Devices/ModbusTcpDevice.cs` — 8 function codes
- `Devices/SiemensS7Device.cs` — S7-1200/1500
- `Devices/MitsubishiFxDevice.cs` — FX series
- `Devices/SimulatedDevice.cs` — no-hardware simulator
- `CommunicationManager.cs` — singleton, driver switch
- `CommunicationStats.cs` — statistics tracking

### DataAccess Layer (WinFormsHMI.DataAccess) — 6 files
- `SQLiteHelper.cs` — connection management, CRUD, transactions
- `DatabaseBackupService.cs` — daily backup, retention
- `DataRetentionService.cs` — cleanup old data
- `Repositories/UserRepository.cs`
- `Repositories/AlarmRepository.cs`
- `Repositories/ProductionRepository.cs`
- `Repositories/LogRepository.cs`

### Business Layer (WinFormsHMI.Business) — 6 files
- `Services/AlarmService.cs` — event-driven, threshold monitoring
- `Services/ProductionService.cs` — statistics, daily/monthly reports
- `Services/UserService.cs` — PBKDF2 auth, role management
- `Services/LogViewerService.cs` — log query/filter
- `EventArgs/DataUpdatedEventArgs.cs`
- `EventArgs/AlarmTriggeredEventArgs.cs`

### UI Layer (WinFormsHMI.UI) — 16 files
- `Program.cs` — Host, DI, global exception handler, Mutex
- `MainForm.cs` — navigation, status bar, panel switching
- `Forms/LoginForm.cs`
- `Forms/DeviceMonitorForm.cs` — HslControls gauges + LiveCharts
- `Forms/AlarmHistoryForm.cs` — DataGridView + export
- `Forms/DataQueryForm.cs` — trend charts + table
- `Forms/ConfigForm.cs` — TabControl settings
- `Forms/DebugForm.cs` — manual read/write, comm log
- `UserControls/RealTimeCurve.cs` — LiveCharts wrapper
- `UserControls/DeviceStatusCard.cs` — HslControls wrapper
- `Resources/Strings.resx` + `Strings.zh-CN.resx` + `Strings.en-US.resx`
- `appsettings.json`
- `NLog.config`
- `app.manifest`

### Test Layer (WinFormsHMI.Tests) — 3 files
- `CommunicationTests.cs`
- `BusinessLogicTests.cs`
- `UITests.cs`

### Documentation
- `Docs/README.md` — comprehensive with 14 interview Q&A

---

## Task Groups

### Group 1: Solution & Project Scaffolding (Tasks 1-7)

### Task 1: Create directory structure

**Files:**
- Create: all project directories

- [ ] **Step 1: Create all directories**

```bash
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.Core/{Interfaces,Models,Global}
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.Communication/Devices
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.DataAccess/Repositories
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.Business/{Services,EventArgs}
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.UI/{Forms,UserControls,Resources}
mkdir -p C:/xiangmu/WinFormsHMI/WinFormsHMI.Tests
mkdir -p C:/xiangmu/WinFormsHMI/Docs
```

### Task 2: Create solution file

**Files:**
- Create: `WinFormsHMI.sln`

- [ ] **Step 1: Generate solution file**

```bash
dotnet new sln -n WinFormsHMI -o C:/xiangmu/WinFormsHMI --force
```

### Task 3: Create Core.csproj

**Files:**
- Create: `WinFormsHMI.Core/WinFormsHMI.Core.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

Add to solution:
```bash
dotnet sln C:/xiangmu/WinFormsHMI/WinFormsHMI.sln add C:/xiangmu/WinFormsHMI/WinFormsHMI.Core/WinFormsHMI.Core.csproj
```

### Task 4: Create Communication.csproj

**Files:**
- Create: `WinFormsHMI.Communication/WinFormsHMI.Communication.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0-windows</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\WinFormsHMI.Core\WinFormsHMI.Core.csproj" />
    <PackageReference Include="HslCommunication" Version="*" />
  </ItemGroup>
</Project>
```

### Task 5: Create DataAccess.csproj

**Files:**
- Create: `WinFormsHMI.DataAccess/WinFormsHMI.DataAccess.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\WinFormsHMI.Core\WinFormsHMI.Core.csproj" />
    <PackageReference Include="System.Data.SQLite.Core" Version="1.0.118" />
  </ItemGroup>
</Project>
```

### Task 6: Create Business.csproj

**Files:**
- Create: `WinFormsHMI.Business/WinFormsHMI.Business.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net8.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\WinFormsHMI.Core\WinFormsHMI.Core.csproj" />
    <ProjectReference Include="..\WinFormsHMI.Communication\WinFormsHMI.Communication.csproj" />
    <ProjectReference Include="..\WinFormsHMI.DataAccess\WinFormsHMI.DataAccess.csproj" />
  </ItemGroup>
</Project>
```

### Task 7: Create UI.csproj and Tests.csproj

**Files:**
- Create: `WinFormsHMI.UI/WinFormsHMI.UI.csproj`, `WinFormsHMI.Tests/WinFormsHMI.Tests.csproj`

UI.csproj includes: Microsoft.Extensions.Configuration.Json, Microsoft.Extensions.DependencyInjection, NLog.Extensions.Logging, LiveCharts.WinForms, HslControls, EPPlus, plus project refs to all 4 layers.

Tests.csproj includes: xUnit, Moq, FlaUI, Microsoft.NET.Test.Sdk, coverlet, plus project refs to all projects.

### Group 2: Core Layer (Tasks 8-15)

### Task 8: OperationResult and EventArgs
Create `Models/OperationResult.cs` with `OperationResult` and `OperationResult<T>` classes (IsSuccess, Message, ErrorCode, Data).
Create `EventArgs/ConnectionChangedEventArgs.cs`, `DataReceivedEventArgs.cs`, `DataUpdatedEventArgs.cs`, `AlarmTriggeredEventArgs.cs`.
Create `Models/AlarmModel.cs`, `Models/UserModel.cs`, `Models/ProductionData.cs` as POCOs matching DB tables.

### Task 9: Core Interfaces
Create all interfaces matching the spec signatures exactly.

### Task 10: DeviceConfig and GlobalVariables
Create config models matching appsettings.json structure. Create GlobalVariables with app-wide constants.

### Group 3: Communication Layer (Tasks 11-16)

### Task 11: SimulatedDevice
Timer-based data generation, all IPlcCommunication methods, no external dependencies.

### Task 12: ModbusTcpDevice
All 8 function codes via HslCommunication.Modbus.ModbusTcpNet. Address parsing "1-40001".

### Task 13: SiemensS7Device and MitsubishiFxDevice
S7: SiemensS7Net, DB block reads. FX: MelsecFxSerial, M/D/X/Y addressing.

### Task 14: CommunicationManager
Singleton, IConfiguration-driven device creation, SwitchDriver(), reconnection with exponential backoff (1s→2s→4s→8s→30s max), heartbeat every 5s, 3 failures trigger disconnect.

### Task 15: CommunicationStats
Track success rate, average response time for DebugForm display.

### Group 4: DataAccess Layer (Tasks 16-23)

### Task 16: SQLiteHelper
Connection management, ExecuteNonQuery, ExecuteScalar, ExecuteReader, transaction support, batch insert.

### Task 17: Database initialization
CREATE TABLE statements for all 5 tables per spec.

### Task 18-21: Repositories
UserRepository, AlarmRepository, ProductionRepository, LogRepository implementing IDataRepository<T>.

### Task 22: DatabaseBackupService
Timer-based (2AM daily), backup to Backup folder, 30-day retention.

### Task 23: DataRetentionService
Startup cleanup of records older than configurable days.

### Group 5: Business Layer (Tasks 24-28)

### Task 24: UserService
PBKDF2 password hashing, login validation, role management, login/logout logging.

### Task 25: AlarmService
Event subscription to DataReceived events, threshold comparison, alarm creation + DB persistence, sound playback, acknowledgment workflow.

### Task 26: ProductionService
Real-time count tracking, good/bad count, production rate calculation, daily/monthly report queries.

### Task 27: LogViewerService
Query logs from DB and NLog files, filter by level/time/keyword.

### Group 6: UI Layer (Tasks 28-38)

### Task 28: Program.cs
Host builder, DI service registration (all services as singletons/scoped), global exception handlers (Application.ThreadException + AppDomain.UnhandledException), Mutex for single instance, app.manifest with DPI awareness.

### Task 29: MainForm
Left navigation (TreeView/ListView), right Panel container, bottom StatusStrip (runtime, memory, connection LED, user, language button). Form switching logic. Role-based menu visibility.

### Task 30: LoginForm
Username/password, calls UserService, returns DialogResult.

### Task 31: DeviceMonitorForm
Top: DeviceStatusCard user controls (HslControls gauges + indicators). Bottom: RealTimeCurve (LiveCharts dual Y-axis for temp/pressure). 500ms refresh timer reading from ConcurrentDictionary cache.

### Task 32: AlarmHistoryForm
DataGridView with alarm records. Top filter panel (date range, level, ack status). EPPlus export to Excel.

### Task 33: DataQueryForm
Date range + type filter. Chart view (LiveCharts trend) + table view (DataGridView). Export.

### Task 34: ConfigForm
TabControl: Communication settings (driver type, IP/port/station), alarm thresholds, system params (refresh interval, retention days, backup time), language selector.

### Task 35: DebugForm
Manual address/value read/write. RichTextBox communication log with timestamps. Success rate + avg response time stats.

### Task 36: RealTimeCurve UserControl
LiveCharts CartesianChart wrapper with configurable axes, auto-scroll, line series management.

### Task 37: DeviceStatusCard UserControl
HslControls gauge + label + indicator light composite control.

### Task 38: Resources & Configuration
Create Strings.resx (default EN), Strings.zh-CN.resx, Strings.en-US.resx. appsettings.json per spec. NLog.config with file + console targets.

### Group 7: Tests (Tasks 39-41)

### Task 39: CommunicationTests
Moq HslCommunication internals, test reconnection backoff timing, timeout handling, address parsing, data format conversion.

### Task 40: BusinessLogicTests
Test AlarmService threshold logic, ProductionService counting + rate calculation, UserService password hash + role permissions.

### Task 41: UITests
FlaUI: Login success → MainForm visible. Alarm popup appears → acknowledge → disappears.

### Group 8: Documentation (Task 42)

### Task 42: README.md
14 interview knowledge points with full answers per spec, project structure, build instructions, publish script.

---
