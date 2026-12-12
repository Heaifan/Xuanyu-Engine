# XYE-LNX-1212-HO01｜XYR 研发交接

**这个分支只存交接包，工作树的引擎仍是 E6。** 获取精确候选要导入 Git bundles、单独检出选定对象，或者在表中的确切基线上应用一个补丁。没有开始 R06、没有把 C08/C09/C06 叠加、没有把任何候选合入 E6。原始性能证据不随分支公开，仍按各轮单独归档。

## 版本谱系

- 正式 E6：`c9386e4d787f4536de1a39550b5b4965db1eefd5`，父提交 `aa8047159edb96cb83139d63ce4c3a3bd88cb76b` 为 XYA 后缀整改，其父提交是 B04。
- B04：`4d35e7dc56c31938e5c0bd1a214e9fae2342b422`。**C07-A 是在 B04 上运行的定位夹具，没有生产修改或单独引擎提交。** 用 B04/C07-A 恢复，并从夹具重跑，不把 R05 强制内联负实验当成 C07 成果。
- R03 B04 谱系：从 B04 可独立还原 C02-F01（B）与 C03-B01（C）。历史 D-B04 已含这两项，父提交是 B；R04 F-B04 基于这个 D-B04 修正宽输出。
- R03 正式基线移植 D-E6：`d4144bf065b6d37afd2ce5f676f7eb19889213e2`，C02 移植中间父提交 `c939a679e56ab5557c6bc796fb0a3b84fd199bd2`。R04 F 俗称正式基线移植 F，但仍是**本地研究候选**，为 `b66d69e408c6e3a7b1f95a2f0ca6c3543a9779e2`，父提交 D-E6；不要把它与 B04 谱系的 F `cb1637dc70839f03aa25399ec2759107d39beb23` 混为一谈。
- C08-A `7aac2ea2535cff0cf04f718a18cda245be8872bb` 和 C09-A `01eef90957aef3bd0e1db86dea3d1ab2659720fe` **分别以本地 F 为直接父提交**。两者不是前后依赖关系。
- C06-A `04f084bb6289f43ed37c5dfed1e3125c1965c3d5` 从 B04 起步；C06-B `1b492397268202c910eb644019a59c8ddfa5b36d` 则把同一输入绑定方案移植到历史 **D-B04**。C06-B 的父提交不是 R04 F、不是 C08/C09，也没有验证过任意叠加。
- R02 最初本地记录为 C02-F01 `a95a591802742104596432e080b051b76306a1b3`、C03-B01 `ec0b10f123823185e6af84babc2886aaa789ab8a`。交接的 B/C 是 R03 从原始补丁逐字节重放后的实际对照对象，分别为 `21aa30e3d74180e01375fe5e82d4249c5e652de8` 和 `65b514d379c6695789d58360a2a0bf48460b349e`；不能把重放提交 SHA 冒充 R02 原对象。

[variants.tsv](variants.tsv) 四列为标签、完整目标 SHA、该行补丁所需完整底座 SHA、补丁文件。对没有补丁的源码，用精确提交或同对象别名。D/E6→F 完整补丁等多提交合并差异不代表实际直接父提交；Git bundle 保留真实提交图。

## Codex 首选：恢复原对象与跑测试

在一份新的 Linux 工作区或 Git Bash 中执行；建议 Debian 13、.NET SDK 10.0.400（仓库 global.json）。默认从原仓库只读克隆 E6 作对象底座；若本地已完整克隆 E6，可把该仓库路径作为 init 的第三参数。不要在正在做功能开发的仓库里运行补丁。

```bash
git clone --single-branch --branch research/xyr-lnx-1212 \
  https://github.com/Heaifan/Xuanyu-Engine.git HO01-handoff
P="$PWD/HO01-handoff/docs/research/xyr-lnx-1212"
W="$PWD/HO01-replay"                           # 必须不存在
bash "$P/reproduce.sh" list
bash "$P/reproduce.sh" init "$W"              # 导入全部原对象并校验十个补丁还原的 Git tree
for version in F C08-A C09-A C06-A C06-B C07-A; do
  bash "$P/reproduce.sh" test "$W" "$version"  # 各自按原 SHA detached，Simulation Release + TRX
done
bash "$P/reproduce.sh" full "$W" C08-A        # 可选：一口气顺序跑全六工程
bash "$P/reproduce.sh" full "$W" C09-A
```

用 `DOTNET_EXE` 指向 SDK 的 dotnet 可执行文件；离线环境可给 `NUGET_PACKAGES` 和 `HO01_NUGET_SOURCE` 指定同一已预热 NuGet 缓存。全量渲染测试若需 Mesa 软件 Vulkan，配置合适的 ICD；没有真实 HGT 数据时既有用例可跳过，记录实际数字。这里不代表 Windows GUI 或 GPU 验收。各版本生成物只留在独立工作区；不要把本地 refs、TRX 或结果推到 E6。

### 可选测试夹具

```bash
mkdir -p "$W/samples"
bash "$P/reproduce.sh" probe "$W" C07-A c07 1 >"$W/samples/c07.csv"
bash "$P/reproduce.sh" probe "$W" C06-B c06 C06-B >"$W/samples/c06.csv"
bash "$P/reproduce.sh" probe "$W" C08-A c08 C08 >"$W/samples/c08.csv"
bash "$P/reproduce.sh" probe "$W" C09-A c09 C09 原始C04-独立-100 >"$W/samples/c09.csv"
for version in F C08-A C09-A; do
  bash "$P/reproduce.sh" probe "$W" "$version" oracle >"$W/samples/oracle-$version.jsonl"
  bash "$P/reproduce.sh" probe "$W" "$version" c04 Partitioned 1000 30 30 20261212 \
    "$W/samples/session-$version" Independent
done
cmp "$W/samples/oracle-F.jsonl" "$W/samples/oracle-C08-A.jsonl"
cmp "$W/samples/oracle-F.jsonl" "$W/samples/oracle-C09-A.jsonl"
```

`probes.tar.gz` 含源码夹具（无 DLL、无原始性能 CSV），包括 `c04` 原始 ECS 独立变量／重复变量和三种原生 C# 对照、`c05` 宽输出与分支、`native` 预分配与展开、`c06` 实测输入绑定、`c07` 深分支、`c08` 帧布局、`c09` 原式归约、`oracle` 独立语义交叉检查。三种 C# 模式分别为 Native / NativeSized / NativeTuned；保持相同结果快照协议。完整性能复核应当固定同一可用逻辑核（可设 `BENCH_CPU`）、跨进程轮换，保存全部数据；不要引用上述 smoke 来宣称性能结论。

## 补丁手工应用顺序（每条独立）

- E6 → F：只应用 `06-E6-to-F-complete.patch`。或者 E6 → `04` → D-E6 → `05` → F；**不能重复应用**完整补丁和两个增量。B04 → `03` → D-B04 → `05` → F-B04。
- 已处在精确 F：选择 `09-F-to-C08-A.patch` **或** `10-F-to-C09-A.patch`。不可先后套用。
- C06-A：B04 → `07-B04-to-C06-A.patch`。C06-B：B04 → `03-B04-to-D.patch` → `08-D-to-C06-B.patch`。B/C 单独为 B04 → `01` 或 B04 → `02`。C07-A 不打补丁。

手工复原以 `git apply --check` 后 `git apply --index` 为准；补丁只重建相同源码树，不重建原提交 ID。需要原 ID 时用上述 bundles。另附校验清单；`verify` 在独立临时 Git index 中比较每份补丁产生的树与对应实际实验树，不改任何工作树。

## 保留的结论与边界

C08 主要减少帧内存和 GC，不能把每个真实 Tick 的改善当成保证。C09 缩短原始输出归约但不去槽；115 次真实会话在两候选分别运行时输出/随机状态一致，10 万实体 30 Hz 仍不达实时。C06 保留为不同历史底座的输入绑定实验。C07 在 B04 看到八层全分支分段收益及更高的冷编译成本，四层不稳定。R04 F 的宽输出修正保留了相对 D 的深分支代价，R05 的强制内联只是互换该代价；它不是本分支的实施候选。任何新 R06 组合或正式集成均另走审查。

[查看本轮交接复跑记录](VERIFICATION.md)。
