using System.Numerics;
using XuanYu.Editor.Camera;
using XuanYu.Editor.Preview;
using XuanYu.Runtime;

namespace XuanYu.Editor.Pages;

public sealed partial class Workbench
{
    private ViewportCamera? _runtimeCamera;
    private GameCameraKey _heldCameraKeys;
    private PageId _simulationReturnPage;
    public Guid? RuntimeSelectedId { get; private set; }
    public bool CanNavigateRuntimeCamera => CurrentId is PageId.World or PageId.Simulation;
    public ViewportCamera? ActiveCamera => _geoPreview is not null
        ? null
        : IsSimulating ? _runtimeCamera ?? Scene.Camera
        : CurrentId == PageId.Terrain ? TerrainScene.Camera : Scene.Camera;
    public void SelectRuntimeEntity(Guid? id) => RuntimeSelectedId =
        id is Guid value && Simulation.RunningWorld?.Find(value) is not null ? id : null;

    public IReadOnlyList<EntityOverlayNode> CaptureViewportEntityOverlay(Matrix4x4 projection,
        uint width, uint height, GeoRenderFrame? geographic = null) =>
        _runtimeBridge is null ? Scene.CaptureEntityOverlay(projection, width, height, geographic)
        : PreviewScene.CaptureEntityOverlay(Simulation.RunningWorld!, _runtimeBridge,
            projection, width, height, geographic);

    public void StartSimulation()
    {
        ViewportCamera? editorCamera = ActiveCamera;
        StartProjectSimulation();
        Simulation.EnableHistory(600);
        _simulationReturnPage = CurrentId;
        RuntimeSelectedId = null;
        _runtimeCamera = editorCamera?.Copy();
        _geoPreview?.BeginRuntimeCamera();
        ResetCameraKeys();
        _runtimeBridge = CreateRuntimeBridge();
        Log.Write($"模拟开始：已建立独立 World 副本，目标 {Simulation.TickRate} Hz");
        Log.Write($"[XYR/随机] 本次实际种子：{Simulation.Random.Seed}（{(SimulationSeed.HasValue ? "固定" : "自动")}）");
        NavigateSimulationPage(PageId.Simulation);
    }

    public void StopSimulation()
    {
        double seconds = Simulation.ElapsedSeconds;
        Simulation.Stop(); _runMechanismTracks.Clear();
        RuntimeSelectedId = null;
        _runtimeBridge = null;
        _runtimeCamera = null;
        _geoPreview?.EndRuntimeCamera();
        ResetCameraKeys();
        Log.Write($"模拟停止：累计 {seconds:0.0} 秒，编辑场景未被替换");
        NavigateSimulationPage(_simulationReturnPage);
    }

    public void SetGameCameraKey(GameCameraKey key, bool down)
    {
        if (key == GameCameraKey.None)
        {
            ResetCameraKeys();
            return;
        }
        if (!IsSimulating || !CanNavigateRuntimeCamera) return;
        if (down) _heldCameraKeys |= key;
        else _heldCameraKeys &= ~key;
    }

    private void NavigateSimulationPage(PageId page)
    {
        if (CurrentId == page) Changed?.Invoke();
        else SwitchTo(page);
    }

    private void ResetCameraKeys() => _heldCameraKeys = GameCameraKey.None;
    private void TickRuntimeCamera(double seconds)
    {
        if (!CanNavigateRuntimeCamera) return;
        int forward = (Has(GameCameraKey.Forward) ? 1 : 0) -
            (Has(GameCameraKey.Backward) ? 1 : 0);
        int right = (Has(GameCameraKey.Right) ? 1 : 0) -
            (Has(GameCameraKey.Left) ? 1 : 0);
        if (forward == 0 && right == 0) return;
        if (_geoPreview is { } geo)
        {
            double meters = Math.Max(4d, geo.Camera.DistanceMeters * 0.25d);
            double delta = meters * seconds;
            if (forward != 0 && right != 0) delta /= Math.Sqrt(2d);
            geo.Camera.MoveGround(forward * delta, right * delta);
            return;
        }
        if (_runtimeCamera is null) return;
        double step = 4d * seconds;
        if (forward != 0 && right != 0) step /= Math.Sqrt(2d);
        _runtimeCamera.MoveGround(forward * step, right * step);
    }

    private bool Has(GameCameraKey key) => (_heldCameraKeys & key) != 0;
    private WorldRenderBridge CreateRuntimeBridge() => Scene.CreateRuntimeBridge(Simulation.RunningWorld!);
}