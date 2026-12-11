# XYE File Format V1.0

基线：XYA-FMT-R01，E6。

| 文件类型 | 正式后缀 | 兼容旧后缀 |
| --- | --- | --- |
| 项目入口 | .xyprj | .xyproject |
| 世界场景 | .xyscn | .xyscene |
| 地形地图 | .xymap | 不变 |
| 离线高程瓦片 | .xyt | 不变 |
| XYL 对象 | .xyobj | .xylobj |
| XYL 模型 | .xymdl | .xylmodel |
| XYL 复合模型 | .xycmp | .xylcomposite |
| XYL 实验 | .xyexp | .xylexperiment |
| XYR 机制 | .xyrwf | .xyrworkflow |
| 内部高程缓存 | .xyhgt | .xyheight（缓存可重新生成） |

新项目入口固定为 project.xyprj，默认场景为 Default.xyscn。新建、另存及导入使用新版专用后缀；旧工程和旧资产仍能读取及原位保存，直到显式迁移。项目与资产的身份、序列化版本、JSON 字段和二进制编码不因后缀调整而改变。

XYS 交换 JSON、XYLab JSON/ZIP 交换协议、SVG、.asset-id 身份元数据均不改变。ZIP v1 内部条目继续保留历史名称，保证旧版交换读取器可识别。新导入到项目的材料使用新版后缀。

## 迁移

先备份并关闭工程，在最近项目右键菜单选择“迁移至新版文件后缀…”。只改变项目内旧版专用文件和相应身份文件的名字，不覆盖目标文件；目标重名时在执行前停止。迁移不读取或改写资源内容。若磁盘权限或文件占用导致中途停止，已完成的文件对保持有效；解决问题后可再次执行。项目外的历史缓存不自动删除，下一次生成使用 .xyhgt。