# R10 全局公共图标统一 · 第一批源码清单

- 分支：XYUI；审计基线：`4ae417770d86eca381480304303f32d9b932f829`（R09 冻结）。
- 本批清单不是 G01–G23 全量冻结证明。已恢复可确认的 SVG 路径和明确选型，未能恢复完整 G 编号到最终设计的映射；不猜测缺失设计。
- 公共工具路径：`XuanYu.UI/Theme/Icons/EditorIconPaths.cs`；渲染：`EditorIconGlyphs.cs`；共享 SVG 载入：`EditorSvgGeometry.cs`。树资源保持现有语义颜色及占位。
- [本批 Gallery（SVG）](references/R10-icon-gallery.svg) 仅展示有实际调用的资源；不是运行态截图。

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
| `AddInput` | 添加输入 A | XylPanel.ModelNodeTools.cs |
| `AddOutput` | 添加输出 A | XylPanel.ModelNodeTools.cs |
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

## 已知批准、尚未确认入口或未接入

| 键 | 语义 | 可恢复的 SVG 路径（24×24） | 状态 |
|---|---|---|---|
| Curve | 曲线 | `M3 20C10 20 14 4 21 4`；端点 r2.2，(3,20)/(21,4) | BLOCKED：实际调用与最终设计细节待复核 |
| Unbind | 解除绑定 | `M13 6L16 3A4 4 0 0 1 22 9L19 12 M11 18L8 21A4 4 0 0 1 2 15L5 12 M3 3L21 21` | BLOCKED：实际调用与最终设计细节待复核 |
| Inherit | 继承 | `M2 2H13V9H2Z M2 15H10V22H2Z M13 5H21V18H13 M17 14L13 18L17 22` | BLOCKED：实际调用与最终设计细节待复核 |
| Convert | 转换 | `M3 10V8Q3 3 9 3 M1 7L3 10L6 7 M21 14V16Q21 21 15 21 M18 17L21 14L23 17`；填充 M14 2H21Q23 2 23 4V9Q23 11 21 11H14Q12 11 12 9V4Q12 2 14 2Z M3 13H10Q12 13 12 15V20Q12 22 10 22H3Q1 22 1 20V15Q1 13 3 13Z | BLOCKED：实际调用与最终设计细节待复核 |
| Material | 材质 | `M2 7L12 2L22 7L12 12Z M2 12L12 17L22 12 M2 17L12 22L22 17` | BLOCKED：实际调用与最终设计细节待复核 |
| Puzzle | 拼图 | `M3 6H8V4A4 4 0 0 1 16 4V6H21V11H22A3 3 0 0 1 22 17H21V22H15V20A3 3 0 0 0 9 20V22H3V16H5A3 3 0 0 0 5 10H3Z`；填充 | BLOCKED：实际调用与最终设计细节待复核 |
| Brush | 画笔 | `M9 13L18 3Q20 1 22 3Q24 5 22 7L12 16Z M9 13Q3 12 4 18Q4 21 1 22Q11 24 12 16` | BLOCKED：实际调用与最终设计细节待复核 |
| Bucket | 填充桶 | `M3 10L10 3L19 12L11 20Z M3 10H17 M6 2L12 8 M21 14Q17 19 21 21Q25 19 21 14Z` | BLOCKED：实际调用与最终设计细节待复核 |

## 未完成的边界

- G01–G23 完整最终版本清单、未检索生产入口、尚存本地绘制与文字图标、监视器两份内容不同的 SVG 资源：未完成；不得宣称全局 100% 统一。
- 树文件图标按扩展名映射；其他硬编码资源键需要后续检索；预留设计未加入生产 Gallery。
- Gallery 未在基线树中发现既有运行态实现，本批只提供源码对应的 SVG 图册，不新增编辑器工作区。
- Native Parser、完整 5+100、SRP（人工复审）、Release 0W0E、XYT CPU、run DLL 同步、GUI 深浅主题均缺本机工具链或实际运行证据，BLOCKED。
