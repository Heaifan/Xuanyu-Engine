using XuanYu.World.Maps;
using Xunit;

namespace XuanYu.World.Tests.Maps;

public sealed class test_G07PageLoading
{
    [G07DataFact]
    public async Task DirectCache_RejectsMissingDataAndReclaimsEveryCycle()
    {
        var catalog = Catalog();
        var loader = new GeoUnifiedTileLoader(catalog, 256L * 1024 * 1024);
        var cache = new GeoUnifiedPageCache(loader, new GeoUnifiedSamples(catalog, "v1", loader));
        var tile = new GeoUnifiedTile(6, 529, 199);
        Assert.Throws<InvalidOperationException>(() => cache.Acquire(tile));
        Assert.Equal(0, loader.ReservedBytes);
        for (int i = 0; i < 3; i++)
        {
            await loader.Request(23, 120); await loader.Request(23, 121);
            long rawBytes = loader.ReservedBytes;
            using (var lease = cache.Acquire(tile))
            {
                Assert.Equal(GeoSampleStatus.Valid, lease.Page.StatusAt(0, 0));
                Assert.True(loader.ReservedBytes > rawBytes);
                Assert.False(cache.Evict(tile));
            }
            Assert.True(cache.Evict(tile));
            Assert.Equal(rawBytes, loader.ReservedBytes);
            Assert.True(loader.Release(23, 120)); Assert.True(loader.Release(23, 121));
            Assert.Equal(0, loader.ReservedBytes);
        }
    }

    [G07DataFact]
    public async Task Request_ReusesPinnedPageAndProtectsItsBudgetAfterRawEviction()
    {
        var catalog = Catalog();
        var loader = new GeoUnifiedTileLoader(catalog, 256L * 1024 * 1024);
        var cache = new GeoUnifiedPageCache(loader, new GeoUnifiedSamples(catalog, "v1", loader));
        var pages = new GeoUnifiedPageLoader(catalog, loader, cache);
        var tile = new GeoUnifiedTile(6, 529, 199);
        GeoUnifiedHeightPage original;
        long pageOnly;
        using (var first = await pages.RequestAsync(tile).WaitAsync(TimeSpan.FromSeconds(15)))
        using (var second = await pages.RequestAsync(tile).WaitAsync(TimeSpan.FromSeconds(15)))
        {
            original = first.Page;
            Assert.Same(original, second.Page);
            Assert.Equal(GeoSampleStatus.Valid, original.StatusAt(0, 0));
            Assert.False(cache.Evict(tile));
            long before = loader.ReservedBytes;
            Assert.Throws<ArgumentOutOfRangeException>(() => loader.ReleasePage(33L * 33 * 64));
            Assert.Equal(before, loader.ReservedBytes);
            Assert.True(loader.Release(23, 120)); Assert.True(loader.Release(23, 121));
            pageOnly = loader.ReservedBytes;
            Assert.True(pageOnly > 0);
            Assert.Equal(GeoSampleStatus.Valid, first.Page.StatusAt(0, 0));
            first.Dispose();
            Assert.False(cache.Evict(tile));
            Assert.Equal(pageOnly, loader.ReservedBytes);
            Assert.Equal(GeoSampleStatus.Valid, second.Page.StatusAt(0, 0));
        }
        using (var cached = await pages.RequestAsync(tile).WaitAsync(TimeSpan.FromSeconds(15)))
        {
            Assert.Same(original, cached.Page);
            Assert.Equal(GeoSampleStatus.Valid, cached.Page.StatusAt(0, 0));
            Assert.Equal(pageOnly, loader.ReservedBytes);
        }
        Assert.True(cache.Evict(tile));
        Assert.Equal(0, loader.ReservedBytes);
    }

    private static NasademTileCatalog Catalog() => new([
        Environment.GetEnvironmentVariable("XYE_G07_WEST")!,
        Environment.GetEnvironmentVariable("XYE_G07_EAST")!]);
}