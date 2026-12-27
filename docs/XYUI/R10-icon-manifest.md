# R10 全局公共图标统一 · 公共资源与生产接入清单

- 分支：XYUI；审计基线：`4ae417770d86eca381480304303f32d9b932f829`（R09 冻结）。
- 当前清单不是 G01–G23 全量冻结证明。已恢复可确认的 SVG 路径和明确选型，未能恢复完整 G 编号到最终设计的映射；不猜测缺失设计。
- 公共工具路径：`XuanYu.UI/Theme/Icons/EditorIconPaths.cs`；渲染：`EditorIconGlyphs.cs`；共享 SVG 载入：`EditorSvgGeometry.cs`。树资源保持现有语义颜色及占位。
- [当前 Gallery（SVG）](references/R10-icon-gallery.svg) 仅展示有实际调用的资源；不是运行态截图。

## 已接入（待验收）

| 公共键 | 设计 | 真实入口（源码引用） |
|---|---|---|
| `More` | 更多 | XyvPanel.LayerToolbar.cs、EditorSearchControls.cs、XyrWorkflowPanel.Visuals.cs |
| `Search` | 搜索 | ResourceBrowserLayout.cs |
| `Variable` | 变量 B | XyrWorkflowChoice.cs、XyrWorkflowPanel.Visuals.cs、XyrWorkflowPanel.BindingLayout.cs |
| `Formula` | 公式 | XyrWorkflowPanel.Inline.cs、XylEditRow.cs、XyrWorkflowPanel.Visuals.cs、XyrWorkflowPanel.BindingLayout.cs |
| `GroundMove` | 贴地移动 A | TopToolRow.Icons.cs |
| `Generate` | 生成 B | TopToolRow.Icons.cs |
| `Sculpt` | 雕刻 V6 A | TopToolRow.Icons.cs |
| `Sky` | 天空 | TopToolRow.Icons.cs |
| `Engineering` | 工程 | TopToolRow.Icons.cs |
| `VectorAnimation` | 矢量动画 | TopToolRow.Icons.cs、XyvPanel.Layout.cs |
| `Refresh` | 刷新 | TopToolRow.Icons.cs、TopToolRow.Workspaces.cs |
| `Rotate` | 旋转 | TopToolRow.Icons.cs |
| `NodeEdit` | 节点编辑 | XyvPanel.Drawing.cs |
| `Pen` | 钢笔 | XyvPanel.Drawing.cs |
| `KeyInsert` | 插入关键帧 | XyvPanel.KeyCommands.cs |
| `KeyDelete` | 删除关键帧 | XyvPanel.KeyCommands.cs |
| `KeyCopy` | 复制关键帧 | XyvPanel.KeyCommands.cs |
| `KeyPaste` | 粘贴关键帧 | XyvPanel.KeyCommands.cs |
| `Isolate` | 隔离 | XyvPanel.LayerToolbar.cs、XyvPanel.LayerFocus.cs |
| `AddInput` | 添加输入 A | XylPanel.ModelNodeTools.cs、XylMathPanel.Graph.cs、XylMathPanel.Table.cs |
| `AddOutput` | 添加输出 A | XylPanel.ModelNodeTools.cs、XylMathPanel.Graph.cs |
| `Add` | 添加（现有路径复用） | XylPanel.ModelNodeTools.cs、EditorChoicePopup.Rows.cs、XylObjectPanel.Tools.cs、XylObjectPanel.Rows.cs |
| `Close` | 关闭（现有路径复用） | TopToolRow.Icons.cs、EditorChoicePopup.Rows.cs |
| `File` | 文件（现有路径复用） | EditorChoicePopup.cs、EditorAssetChoices.cs |
| `Open` | 打开（现有路径复用） | TopToolRow.Icons.cs、TopToolRow.Workspaces.cs、XyvPanel.Toolbar.cs、XysPanel.Toolbar.cs |
| `Save` | 保存（现有路径复用） | TopToolRow.Icons.cs、XyvPanel.Toolbar.cs、XysPanel.Toolbar.cs、XyrWorkflowPanel.Commands.cs、XylMathPanel.Tools.cs、XylObjectPanel.Tools.cs |
| `Undo` | 撤销（现有路径复用） | TopToolRow.Icons.cs、XyvPanel.Toolbar.cs、XysPanel.Toolbar.cs、XyrWorkflowPanel.Commands.cs、XylMathPanel.Tools.cs、XylObjectPanel.Tools.cs |
| `Redo` | 重做（现有路径复用） | TopToolRow.Icons.cs、XyvPanel.Toolbar.cs、XysPanel.Toolbar.cs、XyrWorkflowPanel.Commands.cs、XylMathPanel.Tools.cs、XylObjectPanel.Tools.cs |
| `NewFile` | 新建文件（现有路径复用） | TopToolRow.Icons.cs、TopToolRow.Workspaces.cs、XyvPanel.Toolbar.cs、XyrWorkflowPanel.Commands.cs、XylMathPanel.Tools.cs |
| `Delete` | 删除（现有路径复用） | XyrWorkflowPanel.Commands.cs |
| `Debug` | 调试 | LogPanel.Mechanisms.cs |
| `SmoothGround` | 平滑 | TerrainWorkspaceToolbar.Layout.cs |
| `Constant` | 常量 B | XyrWorkflowPanel.BindingLayout.cs |
| `Integer` | 整数 | EditorPropertyChoices.cs |
| `Float` | 浮点数 | EditorPropertyChoices.cs |
| `Boolean` | 布尔 | EditorPropertyChoices.cs |
| `String` | 字符串 | EditorPropertyChoices.cs |
| `Reference` | 绑定 / 引用 | EditorPropertyChoices.cs |
| `Terrain/terrain` | 地形 | LeftTerrainPanel.Rows / 地图树 |
| `Terrain/heightfield` | 高程场 | LeftTerrainPanel.Rows / DEM 根 |
| `Terrain/terrain-data` | 地形数据 B | LeftTerrainPanel.Dataset / TerrainUiGlyphs / ForFileName |
| `Types/xyl-object` | 对象文件 | LeftSvgIcon / XylObjectPanel |
| `Types/xyl-model` | 模型文件 | LeftSvgIcon.ForFileName (.xymdl/.xycmp) |
| `Types/xyr-workflow` | 工作流文件 | LeftSvgIcon.ForFileName (.xyrwf) |
| `Types/xyl-experiment` | 实验 | LeftSvgIcon.ForFileName (.xyexp) |
| `Nodes/scene` | 场景 | LeftSvgIcon.ForFileName (.xyscn) |
| `Nodes/project` | 项目 | LeftSvgIcon.ForFileName (.xyprj) |

| `Curve` | 曲线 | XyvPanel.Curves.cs |
| `Unbind` | 解除绑定 | XysPanel.ComponentTable.cs |
| `Inherit` | 继承 | XysPanel.ComponentInspector.cs |
| `Convert` | 转换 | XyvPanel.EditInspector.cs |

第二批同义资源补接入：XYV 动画通道隔离共用 Isolate；XYS 属性/组件身份复用已有 tag/blocks；XYL 实验模型材料条目复用 xyl-model。

## D 阶段新增公共命令接入（待验收）

| 公共键 | 已确认入口 |
|---|---|
| Grid / Snap | XylPanel.ModelNodeTools.cs、XyvPanel.Toolbar.cs |
| Play / Stop / Pause / Step | EditorTimelineChrome.cs、TopToolRow.SimulationTime.cs、XyrWorkflowPanel.DebugWindow.cs |
| Previous / Next | TopToolRow.Scroll.cs、XyvPanel.LibraryBrowser.cs、XylExperimentPanel.AnalysisTable.cs |
| Export / Import / SaveAs | TopToolRow.Icons.cs、XyvPanel.Toolbar.cs、XysPanel.Toolbar.cs、XyrWorkflowPanel.Commands.cs |
| Minus / Maximize | EditorNumericInput.cs、TopWindowChrome.cs |
| Check / Info | XylMathPanel.Tools.cs、XylExperimentPanel.AnalysisPlotTools.cs |
| CheckMark | LeftSceneTree.OrganizationMenu.cs |
| Add | EditorAssetChoices.cs、XysPanel.EmptyCards.cs、XylObjectPanel.Commands.cs、XyvPanel.Pages.cs |
| Delete | XyvPanel.Pages.cs、TopToolRow.Icons.cs |

## 已知批准、尚未确认入口或未接入

| 键 | 语义 | 可恢复的 SVG 路径（24×24） | 状态 |
|---|---|---|---|
| Material | 材质 | `M2 7L12 2L22 7L12 12Z M2 12L12 17L22 12 M2 17L12 22L22 17` | G16 整体批准摘要支持，几何已恢复；D-01 预留资源，未确认适用生产入口 |
| Puzzle | 拼图 | `M3 6H8V4A4 4 0 0 1 16 4V6H21V11H22A3 3 0 0 1 22 17H21V22H15V20A3 3 0 0 0 9 20V22H3V16H5A3 3 0 0 0 5 10H3Z`；填充 | G16 整体批准摘要支持，几何已恢复；D-01 预留资源，未确认适用生产入口 |
| Brush | 画笔 | `M9 13L18 3Q20 1 22 3Q24 5 22 7L12 16Z M9 13Q3 12 4 18Q4 21 1 22Q11 24 12 16` | G16 整体批准摘要支持，几何已恢复；D-01 预留资源，未确认适用生产入口 |
| Bucket | 填充桶 | `M3 10L10 3L19 12L11 20Z M3 10H17 M6 2L12 8 M21 14Q17 19 21 21Q25 19 21 14Z` | G16 整体批准摘要支持，几何已恢复；D-01 预留资源，未确认适用生产入口 |

## B 阶段补充证据（2026-12-26）

依据用户提供的 XYE-R10-G01-G23-recovered(1).md（恢复摘要，非完整原文）：
- G01–G15：候选语义分类已恢复，逐项批准及多数几何仍缺失。
- G16：画笔、钢笔、填充、平滑、节点编辑、绑定/引用、解绑、继承、转换、调试、材质、拼图共十二项恢复几何，整体批准摘要支持。
- G17–G21：贴地移动 A、生成 B、雕刻 V6 A、天空、工程、矢量动画、刷新、旋转、关键帧插入/删除/复制/粘贴、隔离、输入输出恢复；逐轮编号及部分单独批准缺失。
- G22：既有资源读取范围恢复，原始路径展示不完整。
- G23-R02：实验、地形、高度场最终几何覆盖旧提案；地形数据 B 明确批准。
- 历史差异已整改：SmoothGroundFill 半径 1.8；AddInput/AddOutput 独立加号线宽 2.3，8fc8b6ed 按用户新批准 A 方案更新几何；GUI 待验收。
- 四项预留几何与恢复档案一致；不等同于生产接入或 GUI 验收。
- B 证据缺口保留 BLOCKED，不阻断有明确依据的 C/D/E/F 施工。

## 未完成的边界

- G01–G23 完整最终版本清单、未检索生产入口、尚存本地绘制与文字图标、监视器两份内容不同的 SVG 资源：未完成；不得宣称全局 100% 统一。
- 树文件图标按扩展名映射；其他硬编码资源键需要后续检索；预留设计未加入生产 Gallery。D-01 不以预留资源强制接入为收官条件。
- Gallery 未在基线树中发现既有运行态实现，本批只提供源码对应的 SVG 图册，不新增编辑器工作区。
- Native Parser、完整 5+100、SRP（人工复审）、Release 0W0E、XYT CPU、run DLL 同步、GUI 深浅主题均缺本机工具链或实际运行证据，BLOCKED。

## D-01｜预留图标处置（2026-12-26）

Material、Puzzle、Brush、Bucket 保留已批准的公共几何及现有渲染支持。已复查 XYS 组件、XYV 绘制与颜色、XYL 实验资产、地形工具栏及表现形式检查器；未确认必须替换的同义生产入口。此结论不代表全仓库无调用。四项登记为预留，不强制接入，不计为 D-01 阻塞；后续发现明确同义入口时按正常公共资源复用规则接入。D-01 处置完成；全局调用点清查与运行验收仍独立待办。

## R10 D-04 — geometry reuse checkpoint (2026-12-26)

- d8f94df4: shared path cache in EditorSvgGeometry; resource SVG and EditorIconGlyphs use the same parser.
- 9f84a204, 454e1ad1: selector, terrain, timeline, XYS and XYR command geometry cache adoption; existing brand static geometry and dynamic asset previews retained.
- 1d1cdd6a: value brackets, numeric outline and add/minus composition; float outline reuses integer geometry. Save, transfer, keyframe and port composition retain approved path definitions.
- 8752f952, d02cb03b: integration regression and allocation/time comparison tests; plot zoom automation names restored.
- Shared geometry must not be mutated by consumers; control transforms and brushes remain per instance. Cache coverage and mutation audit are not yet exhaustive.
- Source checkpoint only. Release, test execution, actual allocation/time measurements, native parser, governance and GUI light/dark regression remain BLOCKED pending evidence. No measured editor memory reduction is claimed.


### R10-D04-D-02 | Local geometry benchmark PASS

- Evidence: user local Release log, 2026-12-26, HEAD `0614688369a95bedb9c7aeb90ae6c451594a9084`; build succeeded in 36.6 s, geometry tests 3 passed / 0 failed / 0 skipped, exit 0.
- Seven measured rounds, 10,000 calls each: median baseline 9055.03 ns/call, median cached 60.46 ns/call; 1147.20 versus 0.00 managed bytes/call in every round.
- D04-D specialized benchmark PASS; warm cache only, not whole-editor memory or rendering performance. D04-E light/dark visual regression remains pending consolidated H acceptance. No other gate inferred from this log.


## D 阶段证据汇总（基线 a2f296e09a84bda592fe6ae39e8d2447d867b8df）

- D01: 四项预留处置完成；D02: 已知重复项整改，未证明全仓库穷尽。
- D03: 8fc8b6ed、c89baa2a、9996eefe、a2f296e0 已处理端口、窗口/分页、欢迎卡片、数学表及 XYS 创建命令；原始扫描清单最终核销仍待完成。
- D04: 0614688 本地 Release 与三项几何测试 PASS；后续提交未重跑，主题 GUI 待 H。
- D05: 当前树 751 个 C# 文件，索引 754 条稳定记录，缺失 3，历史路径/多余 6。仅路径覆盖核对，不等于全维度审计。
- E/F/G/H 尚未收官；Gallery 待 G 同步；不得以本记录代替最终验收。


## G01 | 资源同步检查点

- 基线 350aa50a；Gallery 67 张生产资源卡片，公共命令路径从当前 EditorIconPaths 常量展开，端口加号独立线宽 2.3，新增 D 阶段 16 项命令卡片。保留原树资源预览，未重新验证其几何；Gallery 为静态预览，不等同运行态。
- D05 路径索引已于 b6856f05 核对为 751 活跃记录、6 历史记录；此前缺失统计为历史检查点。
- E01–E05、F01–F03 已提交；源码编辑器查找工具栏及剩余本地路径尚待核销，不能宣称全局穷尽。
- H 门禁待本地执行；历史批准缺口继续 BLOCKED。


## H-R01 | 基础图标 B 方案

用户批准七项基础图标 B 方案。公共 Open、Refresh、NewFile、Import、Export 更新，新增语义独立 CloseProject、NewFolder；顶部项目工具栏接入，普通 Close 保持不变。Gallery 69 卡片。资源浏览器剩余本地几何及依赖旧坐标的调用点、测试需本地核销；Release/GUI 待复验。


### H-R02-D02 | Final XYV design approval

G06-V2-C VectorEdit; G07-V2-B VectorAnimation; G08-B NewElement; G09-B Focus (solid center); G10-B Isolate. Approved paths replace provisional geometry in shared resources. Existing callers inherit the update; global caller audit, Gallery synchronization and Release/GUI remain pending.


### H-R02-E01 | Approved geometry gallery sync

All ten H-R02 command cards synchronized from EditorIconPaths at 6f841b60; 7 existing cards refreshed and 3 missing cards added. Focus solid overlay preserved. Static design preview at 1.65 design units, not runtime stroke evidence. Global production caller audit and acceptance remain pending.


### R10-H-R02-F07 | Final toolbar caller audit and shared sizing alignment

- User local audit at HEAD 9be704f9: three EditorCodeStyles.Toolbar() hosts; XYS file command toolbar used 28 DIP buttons with 16 DIP glyphs; source editor command buttons used the same 28/16 DIP local sizing. Local ToolGlyph callers in XYS are semantic illustrations/type indicators (empty-state cards, enum/struct identity, property notes), not duplicate public command glyphs.
- XYR branch/output/absolute/read/write/generic node geometry and time-event glyphs remain domain-specific. XYV source view/edit state glyphs remain distinct. No forced substitutions were made.
- Updated EditorCodeStyles.Icon and XysPanel.BuildFileCommands to call EditorToolStyles.Configure(toolbar: true, iconOnly: true), adopting the frozen 36 DIP button, 12 DIP glyph in a 16 DIP slot, 6x2 DIP padding and shared state tracking. Existing paths, actions, tooltips and accessibility labels retained. Compact XYS context-action factories and standalone ApplyIcon remain unchanged.
- Commits: 2f20828c (source editor command factory); 7a1fae98 (XYS file toolbar); 7a71878a (source editor state-toggle factory). Compact XYS context-action factories remain unchanged; EditorCodeStyles.ApplyIcon state-toggle caller also uses the shared toolbar style. Source-only; Release, automated gates and GUI review pending. Do not infer visual acceptance from commit success.


### R10-H-R02-F08 | Cross-workspace command labels and title-bar minimize glyph

- XYS file toolbar: Open JSON, Save, Save As, Batch Import, Undo and Redo now use the shared 36 DIP vertical icon+label toolbar style; existing command callbacks, shortcuts, tooltips and icon paths are retained.
- XYL object workspace: Save and Save As now use the same labeled toolbar style. Context-only property/tree actions remain compact icon controls.
- XYL experiment workspace: New, Save, Save As, Import, Export, Undo and Redo now use the shared labeled toolbar style. Other compact contextual controls retain their existing layout.
- XYV primary toolbar already used the shared labeled compact-tool configuration; no unnecessary rewrite was made. XYV layer-header actions remain compact because they are local context actions, not file commands.
- Window chrome: the minimize symbol used a zero-height horizontal SVG path, which could collapse under path layout. It is now rendered as a fixed 12 x 2 DIP rounded Border; glyph tracking still updates its foreground. Maximize/restore, close, drag and double-click behavior are unchanged.
- Commits: a5be2447 (XYS labels); 976446bf and b25f996d (XYL object commands); 3a9cf5ad and fb89e0e1 (XYL experiment commands); baa0e4ee (shared experiment toolbar layout); 23969b31 (title-bar minimize glyph).
- Source verification: PASS. GUI verification: PASS (user confirmed acceptance with screenshots of XYS, XYL object workspace and XYV). Release and automated gates (5+100, SRP, XYT CPU, Native Parser, run synchronization) are not evidenced in this acceptance and remain pending.

## H06-C-R01 | XYL icon review

User approved Edit, Ruler, AutoLayout and FitView geometry. Source commits c39e3b9e, 3d2bbb70, f272296e, aa9e01ea, b6b86390, 1215188f, 249e9de9, 15c7fca1.

| Issue | Entry | Source status |
|---|---|---|
| I01–I02 | Math/Cards/XylMathPanel.GraphCards.cs | Edit, Ruler public paths |
| I03–I04 | Design/Models/XylPanel.ModelNodeTools.cs; Math/XylMathPanel.Graph.cs | AutoLayout, FitView public paths |
| I05–I06 | Design/Models/Graph/XylPanel.ModelNodeNavigator.cs | Minus, Close |
| I07–I08 | ModelNodeTools; GraphCards | 12 DIP, 0.9 stroke; local compact buttons retained |
| I09–I10 | Math/Interaction/Tools/XylMathPanel.Tools.cs; XylPanel.Layout.cs | Shared labeled toolbar |
| I11 | Experiments/Resources/Workspace/XylExperimentPanel.Visuals.cs | Types/xyl-model |
| I12 | R10 manifest, static SVG, source index | Updated |

Release, 5+100, SRP, Native Parser, XYT CPU, run and GUI pending. No change to model calculation or persistence. Existing R10 geometry unchanged.

## H06-C-R02 | Readability and shared XYL controls

User rejected R01 GUI and approved B input/output geometry, 16 DIP toolbar glyph in 20 DIP slot, 36 DIP toolbar height, 14 DIP local card glyph and 1.3 DIP stroke. R02 supersedes R01 sizing and the previous input/output geometry. Object, math, legacy model and experiment command call sites now share XYL command controls; object/math share mode controls, inspector groups, table cells and captions. Domain-specific columns and editing behavior remain separate. Source submissions through 26bf20a3. Experiment-specific inspector/table integration and full visual consistency remain unverified. Release, governance, SRP, Native Parser, XYT CPU, run and GUI pending.

## H06-C-R03-V4 | Approved toolbar revision

User approved MathModel C and V3 toolbar: 36 DIP height, square icon-only commands, vertical icon/label, 16 DIP glyph in 20 DIP slot, 4 DIP intra-group and 8 DIP inter-group target. Local card actions remain 24 DIP. Shared toolbar and workspace paths split into partial files. Production changes include XYA asset commands, XYV drawing, terrain tools, XYL object/math/legacy/experiment and XYR return entry. ToolbarDivider connected to main, object, math and legacy node groups through 42f61ef2. Remaining group spacing and all runtime/automated gates require verification; no global PASS claimed.
