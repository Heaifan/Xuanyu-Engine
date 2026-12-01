# XYT｜使用指南与 GPT 施工规范

适用范围：玄域引擎 E6 及后续开发。测试资产规则见同目录 `test-governance.md`。
工具使用 Git、PowerShell、.NET 10、xUnit；不改变六个测试工程及 `run.bat`。

## 1. 日常使用

在仓库根目录运行（Windows PowerShell 可使用以下独立进程）：

- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\XYT\xyt.ps1`
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\XYT\xyt.ps1 -Run`

- 第一条仅生成 JSON 计划；第二条显式执行计划。READY 不等于 PASS。
- 默认比较 HEAD、工作区、暂存区和未跟踪文件。跨提交验收应使用 `-Base <上次已验收提交SHA>`，不能把刚提交的代码自动视为已验收。
- XYV 编辑器路径按 Integration `test_XYV` 过滤；本地雕刻按 World `test_E5` 加 Integration；共享模块按已登记消费者工程运行，跨域取并集。
- NO_ENGINE_TESTS 表示无引擎任务；TOOL_SELFTEST_REQUIRED 表示需验证工具；BLOCKED 表示范围未覆盖、删除待审查或专项条件缺失。不要绕过阻塞。
- 变更 XYT 脚本时，Run 会先执行工具自验；引擎任务先完整 Release 构建，再执行所选测试。此版本不做增量项目构建。

## 2. 专项与阶段验收

当计划要求真实数据时，设置下列环境变量为本机实际绝对路径（不要硬编码进仓库）：

- `XYE_G07_WEST`、`XYE_G07_EAST`：N23E120 / N23E121 NASADEM。
- 北侧 `NASADEM_HGT_n24e120.zip` 位于 WEST 同目录，供队列上限合同使用。
- `XYE_G06_R04_HGT`：N23E120 兼容合同输入；EGM96 GTX 已内置 Core DLL，无需外部路径。
- 涉及 Render 时需显式 `-Gpu`，并由真实 Vulkan 测试证明设备与渲染行为。

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\XYT\xyt.ps1 -Full -Run -Gpu`

- Full 仅用于明确的阶段、发布或共享配置验收；不会放过未审计测试删除。
- 结果在 `artifacts/XYT/run-*/`：plan.json、build.log、各工程 test.log/result.trx 和 result.json。只认本次运行的证据。
- Release 0W0E、每个任务实际执行数大于零、全部 Passed、零失败和零跳过才可判测试 PASS；GUI、性能、多轮压力须各自验收。

## 3. GPT 施工约定

- 先阅读实际生产调用链、已有合同和改动范围；使用现有真实实现，不复制业务逻辑到测试中，不引入新框架。
- 临时实验在阶段收官前清理；新增正式合同须说明独立回归价值，优先扩展既有合同。禁止固定等级或测试数量指标驱动删除。
- 归并或退役须核对独立断言、引用与承接测试，经用户确认后物理删除；新退役路径须同步维护批准清单并验证真实路由。
- 交付按 XY Paste v0.2.2：有序 CREATE/REPLACE 清单、完整源码块首行 `XYPASTE 编号 相对路径`，删除另列明确命令。
- 遵守 5+100、Release、0W0E；默认提供 XYT 计划及定向执行命令，不默认全量；专项与未知范围单独说明。
- 终端验收使用独立 PowerShell 进程或子作用域，避免复用带类型约束的变量。提供本轮实际 TRX/结果报告，不伪造验收数量。
- 未覆盖的路径或新消费者先更新路由并验收；禁止凭阶段号推断所有旧测试可跳过。
- 未通过或未实测的项目如实标注；不替用户提交、回退、清空其他工作。阶段提交只暂存本轮已审查路径。

## 4. 当前边界

路径路由为人工维护的保守映射，不是自动调用图；大范围共享变更可能仍需多数工程。专项需求目前部分按工程而非单个用例判定。Windows PowerShell 已进行工具自验；Linux 工具运行尚未独立验收。最终引擎全量与性能结论以 T02-E 的实测报告为准。