using Xunit;
using XuanYu.World;
using XuanYu.World.Maps;

namespace XuanYu.World.Tests.Maps.Migration;

public sealed class test_A02FullMapMigration
{
    [Fact]
    public void MapContractsBelongToMapAssemblyOnly()
    {
        var map = typeof(GeoTileId).Assembly;
        Assert.Equal("XuanYu.Map", map.GetName().Name);
        Type[] contracts =
        [
            typeof(MapDocument), typeof(TerrainHeightField),
            typeof(TerrainWaterMask), typeof(MapGeoReference),
            typeof(NasademTile), typeof(NasademElevationSource),
            typeof(GeoTerrainViewSession)
        ];
        foreach (Type contract in contracts)
            Assert.Same(map, contract.Assembly);
        var world = typeof(WorldAssemblyMarker).Assembly;
        Assert.Null(world.GetType("XuanYu.World.Maps.MapDocument"));
        Assert.Null(world.GetType("XuanYu.World.Maps.GeoTileId"));
    }

    [Fact]
    public void MapAssembly_ShouldOnlyDependOnCore()
    {
        string[] refs = typeof(MapDocument).Assembly.GetReferencedAssemblies()
            .Select(a => a.Name ?? "")
            .Where(name => name.StartsWith("XuanYu.", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "XuanYu.Core" }, refs);
    }
}