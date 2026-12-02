using System.Numerics;
using Xunit;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS02CR02Squad
{
    private const string Source = """
        {"format":"XYS","version":"0.1.0",
        "types":[
        {"id":"type.role","name":"人员职务","kind":"enum","members":[{"id":"leader","name":"班长","value":0},{"id":"deputy","name":"副班长","value":1},{"id":"gunner","name":"机枪手","value":2},{"id":"assistant","name":"副射手","value":3},{"id":"carrier","name":"弹药手","value":4},{"id":"rifleman","name":"步枪兵","value":5}]},
        {"id":"type.unit_kind","name":"组织类别","kind":"enum","members":[{"id":"squad","name":"班","value":0},{"id":"team","name":"组","value":1}]}
        ],
        "components":[
        {"id":"cmp.identity","name":"身份属性","fields":[{"id":"name","name":"名称","type":"String","default":"未命名"},{"id":"role","name":"职务","type":"type.role","default":"rifleman"}]},
        {"id":"cmp.personnel","name":"人员属性","fields":[{"id":"present","name":"在编","type":"Bool","default":true}]},
        {"id":"cmp.organization","name":"编制属性","fields":[{"id":"year","name":"年代","type":"Int32","default":1941},{"id":"kind","name":"类别","type":"type.unit_kind","default":"squad"}]}
        ],
        "relationTypes":[
        {"id":"rel.belongs","name":"隶属","description":"关系定义示例，未绑定实例；运行时关系由 XYS-03 接入。"}
        ],
        "templates":[
        {"id":"tpl.leader","name":"班长","components":[{"ref":"cmp.identity","values":{"name":"班长","role":"leader"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.deputy","name":"副班长","components":[{"ref":"cmp.identity","values":{"name":"副班长","role":"deputy"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.gunner","name":"机枪手","components":[{"ref":"cmp.identity","values":{"name":"机枪手","role":"gunner"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.assistant","name":"副射手","components":[{"ref":"cmp.identity","values":{"name":"副射手","role":"assistant"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.carrier","name":"弹药手","components":[{"ref":"cmp.identity","values":{"name":"弹药手","role":"carrier"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.rifleman","name":"步枪兵","components":[{"ref":"cmp.identity","values":{"name":"步枪兵","role":"rifleman"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.mg_group","name":"机枪组","description":"用于演示递归装配的逻辑分组，不额外计入人员。","components":[{"ref":"cmp.organization","values":{"kind":"team"}}],"members":[{"id":"gunner","name":"机枪手","template":"tpl.gunner","count":1},{"id":"assistant","name":"副射手","template":"tpl.assistant","count":1},{"id":"carrier","name":"弹药手","template":"tpl.carrier","count":1}]},
        {"id":"tpl.squad_1941","name":"德军1941年步兵班","description":"10名人员；机枪组为建模分组。未内置武器参数或战斗规则。","components":[{"ref":"cmp.organization"}],"members":[{"id":"leader","name":"班长","template":"tpl.leader","count":1},{"id":"deputy","name":"副班长","template":"tpl.deputy","count":1},{"id":"mg","name":"机枪组","template":"tpl.mg_group","count":1},{"id":"riflemen","name":"步枪兵","template":"tpl.rifleman","count":5}]}
        ]}
        """;

    [Fact]
    public void Squad_ExpandsToTenPeopleAndTwoOrganizationNodes()
    {
        var package = XysPackage.Parse(Source);
        var world = new EcsWorld(); package.Register(world);
        var result = package.Instantiate(world, "tpl.squad_1941");
        Assert.Equal(12, world.Count);
        Assert.Equal(new BigInteger(12), package.Templates["tpl.squad_1941"].EntityCount);
        Assert.Equal(12, result.Instances.Select(i => i.Guid).Distinct().Count());
        Assert.Equal(10, result.Instances.Count(i => world.HasDynamic(i.Entity, "cmp.personnel")));
        Assert.Equal(2, result.Instances.Count(i => world.HasDynamic(i.Entity, "cmp.organization")));
        var team = Assert.Single(result.Instances, i => i.TemplateId == "tpl.mg_group");
        Assert.Equal(result.Root, team.Parent!.Value);
        Assert.Equal(3, result.Instances.Count(i => i.Parent == team.Entity));
        var deputy = Assert.Single(result.Instances, i => i.TemplateId == "tpl.deputy");
        Assert.Equal("deputy", world.GetDynamic<string>(deputy.Entity, "cmp.identity", "role"));
        var rifles = result.Instances.Where(i => i.TemplateId == "tpl.rifleman").ToArray();
        Assert.Equal(5, rifles.Length);
        Assert.All(rifles, i => Assert.Equal(result.Root, i.Parent!.Value));
        world.SetDynamic(rifles[0].Entity, "cmp.personnel", "present", false);
        Assert.True(world.GetDynamic<bool>(rifles[1].Entity, "cmp.personnel", "present"));
        Assert.Equal(new BigInteger(12), XysPackage.Parse(package.ToJson()).Templates["tpl.squad_1941"].EntityCount);
    }
}