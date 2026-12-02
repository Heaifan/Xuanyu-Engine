namespace XuanYu.World.Tests.Ecs;

internal static class XysGolden
{
    public const string Blank = """
        {"format":"XYS","version":"0.1.0","types":[],"components":[],"relationTypes":[],"templates":[{"id":"tpl.empty","name":"空白实体","components":[]}]}
        """;

    public const string Example = """
        {
          "format":"XYS","version":"0.1.0",
          "types":[
            {"id":"type.status","name":"状态类型","kind":"enum","members":[{"id":"idle","name":"空闲","value":0},{"id":"active","name":"活动","value":1}]}
          ],
          "components":[
            {"id":"cmp.properties","name":"通用属性","fields":[{"id":"label","name":"名称","type":"String","default":"未命名"},{"id":"amount","name":"数值","type":"Float64","default":0},{"id":"status","name":"状态","type":"type.status","default":"idle"}]},
            {"id":"cmp.link","name":"关联信息","fields":[{"id":"target","name":"关联对象","type":"EntityRef","default":null}]}
          ],
          "relationTypes":[{"id":"rel.associated","name":"关联"}],
          "templates":[
            {"id":"tpl.empty","name":"空白实体","components":[]},
            {"id":"tpl.object","name":"基础对象","components":[{"ref":"cmp.properties","values":{"amount":10}}]},
            {
              "id":"tpl.group","name":"复合对象","components":[],
              "members":[
                {"id":"a","name":"对象 A","template":"tpl.object"},
                {"id":"b","name":"对象 B","template":"tpl.object","overrides":{"addComponents":[{"ref":"cmp.link"}],"values":{"cmp.properties":{"amount":20}}}}
              ],
              "relations":[{"id":"r1","type":"rel.associated","from":[{"slot":"b","index":0}],"to":[{"slot":"a","index":0}]}],
              "bindings":[{"id":"b1","from":[{"slot":"b","index":0}],"component":"cmp.link","field":"target","to":[{"slot":"a","index":0}]}]
            }
          ]
        }
        """;
}