using Xunit;
using System.Numerics;
using XuanYu.World.Ecs;
using XuanYu.World.Xys;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_XYS02CR02Squad
{
    private const string Source = """
        {
        "format":"XYS",
        "version":"0.2.0",
        "types":[
        {"id":"type.role","name":"人员职务","kind":"enum","members":[{"id":"leader","name":"班长","value":0},{"id":"deputy","name":"副班长","value":1},{"id":"gunner","name":"机枪手","value":2},{"id":"assistant","name":"副射手","value":3},{"id":"carrier","name":"弹药手","value":4},{"id":"rifleman","name":"步枪兵","value":5}]},
        {"id":"type.unit_kind","name":"组织类别","kind":"enum","members":[{"id":"squad","name":"班","value":0},{"id":"team","name":"组","value":1}]}
        ],
        "properties":[
        {"id":"property.name","name":"名称","type":"String","default":"未命名"},
        {"id":"property.role","name":"职务","type":"type.role","default":"rifleman"},
        {"id":"property.present","name":"在编","type":"Bool","default":true},
        {"id":"property.year","name":"年代","type":"Int32","default":1941},
        {"id":"property.kind","name":"类别","type":"type.unit_kind","default":"squad"}
        ],
        "components":[
        {"id":"cmp.identity","name":"身份属性","properties":[{"ref":"property.name"},{"ref":"property.role"}]},
        {"id":"cmp.personnel","name":"人员属性","properties":[{"ref":"property.present"}]},
        {"id":"cmp.organization","name":"编制属性","properties":[{"ref":"property.year"},{"ref":"property.kind"}]}
        ],
        "templates":[
        {"id":"tpl.leader","name":"班长","components":[{"ref":"cmp.identity","values":{"property.name":"班长","property.role":"leader"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.deputy","name":"副班长","components":[{"ref":"cmp.identity","values":{"property.name":"副班长","property.role":"deputy"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.gunner","name":"机枪手","components":[{"ref":"cmp.identity","values":{"property.name":"机枪手","property.role":"gunner"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.assistant","name":"副射手","components":[{"ref":"cmp.identity","values":{"property.name":"副射手","property.role":"assistant"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.carrier","name":"弹药手","components":[{"ref":"cmp.identity","values":{"property.name":"弹药手","property.role":"carrier"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.rifleman","name":"步枪兵","components":[{"ref":"cmp.identity","values":{"property.name":"步枪兵","property.role":"rifleman"}},{"ref":"cmp.personnel"}]},
        {"id":"tpl.mg_group","name":"机枪组","components":[{"ref":"cmp.organization","values":{"property.kind":"team"}}],"members":[{"id":"gunner","name":"机枪手","template":"tpl.gunner"},{"id":"assistant","name":"副射手","template":"tpl.assistant"},{"id":"carrier","name":"弹药手","template":"tpl.carrier"}]},
        {"id":"tpl.squad_1941","name":"德军1941年步兵班","components":[{"ref":"cmp.organization"}],"members":[{"id":"leader","name":"班长","template":"tpl.leader"},{"id":"deputy","name":"副班长","template":"tpl.deputy"},{"id":"mg","name":"机枪组","template":"tpl.mg_group"},{"id":"rifle1","name":"步枪兵 01","template":"tpl.rifleman"},{"id":"rifle2","name":"步枪兵 02","template":"tpl.rifleman"},{"id":"rifle3","name":"步枪兵 03","template":"tpl.rifleman"},{"id":"rifle4","name":"步枪兵 04","template":"tpl.rifleman"},{"id":"rifle5","name":"步枪兵 05","template":"tpl.rifleman"}]}
        ]
        }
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
        Assert.Equal("deputy", world.GetDynamic<string>(deputy.Entity, "cmp.identity", "property.role"));
        var rifles = result.Instances.Where(i => i.TemplateId == "tpl.rifleman").ToArray();
        Assert.Equal(5, rifles.Length); Assert.Equal(5, rifles.Select(i => i.SlotId).Distinct().Count());
        Assert.All(rifles, i => Assert.Equal(result.Root, i.Parent!.Value));
        world.SetDynamic(rifles[0].Entity, "cmp.personnel", "property.present", false);
        Assert.True(world.GetDynamic<bool>(rifles[1].Entity, "cmp.personnel", "property.present"));
        Assert.Equal(new BigInteger(12), XysPackage.Parse(package.ToJson()).Templates["tpl.squad_1941"].EntityCount);
    }
}