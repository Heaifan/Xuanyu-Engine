using Avalonia.Controls;
using XuanYu.Editor.Pages;
using XuanYu.Editor.Preview;
using XuanYu.Render.Vulkan;

namespace XuanYu.Editor.UI;

public sealed partial class EditorWindow
{
    private Control CreateViewport(VkContext? vk)
    {
        if (OperatingSystem.IsWindows() && vk is not null)
        {
            _sharedViewport = new ViewportSharedHost(vk, _wb);
            _sharedViewport.Clicked += OnViewportClicked;
            _sharedViewport.RuntimeEntityPicked += RevealRuntimeEntity;
            _sharedViewport.G07TransformCommitted += _inspector.RefreshTransform;
            _sharedViewport.G07PositionChanged += _inspector.RefreshGeographicPosition;
            bool closing = false, released = false;
            Closing += async (_, e) =>
            {
                if (e.Cancel || released) return;
                e.Cancel = true;
                if (closing) return;
                closing = true;
                Console.WriteLine($"[GPU/退出] {Environment.TickCount64} 收到关闭请求");
                await _sharedViewport.StopAsync();
                released = true;
                Avalonia.Threading.Dispatcher.UIThread.Post(Close);
            };
            _wb.Log.Write("E3-06D：中央视口使用 Avalonia GPU 合成");
            return _sharedViewport;
        }
        _nativeViewport = new ViewportBox(_wb.ViewportNote);
        _nativeViewport.BindNavigation(_wb);
        _nativeViewport.Clicked += OnViewportClicked;
        if (vk is not null)
        {
            _ = new ViewportSwapchainSession(_nativeViewport, vk, _wb);
            Closing += (_, e) => { if (!e.Cancel) vk.DetachSurface(); };
        }
        return _nativeViewport;
    }

    private void CreateWorldCube()
    {
        if (_wb.IsSimulating) return;
        if (!_wb.IsGeoTerrainPreview) _wb.Scene.CreateCube();
        else if (_sharedViewport is { } view) view.CreateG07CubeAtTarget();
        else _wb.Log.Warn("当前视口尚未接入全球实体创建。");
    }

    private void CreateWorldLogicEntity()
    {
        if (_wb.CurrentId != PageId.World || _wb.IsSimulating) return;
        if (!_wb.IsGeoTerrainPreview) _wb.Scene.CreateLogicEntity();
        else if (_sharedViewport is { } view) view.CreateG07LogicAtTarget();
        else _wb.Log.Warn("当前视口尚未接入全球实体创建。");
    }

    private void CreateWorldUnit()
    {
        if (_wb.CurrentId != PageId.World || _wb.IsSimulating) return;
        try
        {
            string path = _wb.Scene.UnitIcons.RecentPath;
            if (!_wb.IsGeoTerrainPreview) _wb.CreateLocalUnit(path);
            else if (_sharedViewport is { } view) view.CreateG07UnitAtTarget(path);
            else _wb.Log.Warn("当前视口尚未接入全球实体创建。");
        }
        catch (Exception error) { _wb.Log.Error($"[C03/二维] 创建单位失败：{error.Message}"); }
    }

    private void OnViewportClicked(int x, int y)
    {
        if (_wb.CurrentId != PageId.World && !(_wb.IsSimulating && _wb.CurrentId == PageId.Simulation)) return;
        if (_wb.IsGeoTerrainPreview)
        {
            _sharedViewport?.QueueG07EntityPick(x, y);
            return;
        }
        var (width, height) = _sharedViewport?.PixelSize ?? _nativeViewport?.PixelSize ?? (0u, 0u);
        if (width == 0 || height == 0) return;
        if (_wb.IsSimulating) { RevealRuntimeEntity(_wb.PickRuntimeEntity(x, y, width, height)); return; }
        Guid? hit = PreviewMeshPicker.Pick(_wb.Scene, x, y, width, height);
        if (_wb.Scene.SelectedId == hit) return;
        _wb.Scene.Select(hit);
        _wb.Log.Write(hit is null ? "视口点击空白，已取消选择" : $"视口选中：{_wb.Scene.Selected!.Name}");
    }

    private void RevealRuntimeEntity(Guid? id)
    {
        _leftPanel.RuntimeTree.Refresh(_wb.Simulation.RunningWorld, _wb.RuntimeSelectedId);
        _leftPanel.RuntimeTree.Reveal(id);
    }
}