using XuanYu.World.Ecs;
using Xunit;

namespace XuanYu.World.Tests.Ecs;

public sealed class test_E601AEntityLifecycle
{
    [Fact]
    public void Create_RegistersIdentityAndRejectsInvalidInputs()
    {
        var registry = new EntityRegistry();
        var id = registry.Create();
        Assert.True(registry.TryGetGuid(id, out Guid guid));
        Assert.NotEqual(Guid.Empty, guid);
        Assert.Throws<ArgumentException>(() => registry.Create(guid));
        Assert.Throws<ArgumentException>(() => registry.Create(Guid.Empty));
        foreach (var invalid in new[] { default(EntityId), new EntityId(-1, 1),
            new EntityId(100, 1), new EntityId(id.Index, 0) })
        {
            Assert.False(registry.IsAlive(invalid));
            Assert.False(registry.TryGetGuid(invalid, out Guid missing));
            Assert.Equal(Guid.Empty, missing);
            Assert.False(registry.Destroy(invalid));
        }
        Assert.Equal(1, registry.Count);
        Assert.True(registry.IsAlive(id));
        Assert.True(registry.TryGetId(guid, out var found));
        Assert.Equal(id, found);
        Assert.True(registry.TryGetGuid(id, out var actual));
        Assert.Equal(guid, actual);
    }

    [Fact]
    public void DestroyReuseAndRestore_InvalidateEveryOldHandle()
    {
        var registry = new EntityRegistry();
        Guid guid = Guid.NewGuid();
        var old = registry.Create(guid);
        Assert.True(registry.Destroy(old));
        Assert.False(registry.IsAlive(old));
        Assert.False(registry.TryGetId(guid, out _));
        Assert.False(registry.TryGetGuid(old, out _));
        Assert.False(registry.Destroy(old));
        Assert.Equal(0, registry.Count);
        Guid other = Guid.NewGuid();
        var current = registry.Create(other);
        Assert.Equal(old.Index, current.Index);
        Assert.NotEqual(old.Generation, current.Generation);
        Assert.False(registry.Destroy(old));
        Assert.True(registry.TryGetGuid(current, out var actual));
        Assert.Equal(other, actual);
        Assert.True(registry.Destroy(current));
        var restored = registry.Create(guid);
        Assert.False(registry.IsAlive(old));
        Assert.False(registry.IsAlive(current));
        Assert.True(registry.TryGetId(guid, out var found));
        Assert.Equal(restored, found);
    }

    [Fact]
    public void SeparateRegistries_IsolatePersistentIdentity()
    {
        var editor = new EntityRegistry(); var runtime = new EntityRegistry();
        Guid guid = Guid.NewGuid();
        var id = editor.Create(guid);
        Assert.True(runtime.Destroy(runtime.Create(guid)));
        Assert.True(editor.IsAlive(id));
        Assert.True(editor.TryGetId(guid, out var found));
        Assert.Equal(id, found);
        Assert.False(runtime.TryGetId(guid, out _));
        Assert.Equal(1, editor.Count); Assert.Equal(0, runtime.Count);
    }

    [Fact]
    public void Churn_PreservesSurvivorsAndRejectsEveryRetiredHandle()
    {
        const int count = 4096;
        var registry = new EntityRegistry();
        var original = Enumerable.Range(0, count).Select(_ => Guid.NewGuid())
            .Select(guid => (Guid: guid, Id: registry.Create(guid))).ToArray();
        for (int i = 0; i < count; i += 2) Assert.True(registry.Destroy(original[i].Id));
        Assert.Equal(count / 2, registry.Count);
        for (int i = 0; i < count / 2; i++)
        {
            var id = registry.Create(); Assert.InRange(id.Index, 0, count - 1);
            Assert.True(registry.TryGetGuid(id, out var guid));
            Assert.True(registry.TryGetId(guid, out var found)); Assert.Equal(id, found);
        }
        for (int i = 0; i < count; i++)
        {
            var (guid, id) = original[i];
            Assert.Equal(i % 2 != 0, registry.IsAlive(id));
            Assert.Equal(i % 2 != 0, registry.TryGetId(guid, out var found));
            if (i % 2 == 0) continue;
            Assert.Equal(id, found);
            Assert.True(registry.TryGetGuid(id, out var actual)); Assert.Equal(guid, actual);
        }
        Assert.Equal(count, registry.Count);
    }
}