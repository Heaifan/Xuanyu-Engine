using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using XuanYu.Editor.Xyv;

namespace XuanYu.Editor.UI;

internal sealed partial class XyvPanel
{
    private void WireAssetDrag(Button tile,string path)
    {
        IPointer? pointer=null; Point start=default;
        tile.AddHandler(InputElement.PointerPressedEvent,(_,e)=>
        {
            if (!ReferenceEquals(Child,_vectorWorkspace) ||
                _document.SymbolKind!=SymbolDocumentKind.Composite || !e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            pointer=e.Pointer; start=e.GetPosition(tile); pointer.Capture(tile); e.Handled=true;
        },RoutingStrategies.Tunnel);
        tile.AddHandler(InputElement.PointerReleasedEvent,(_,e)=>
        {
            if (pointer is null || e.Pointer!=pointer || e.GetCurrentPoint(tile).Properties.IsLeftButtonPressed) return;
            var end=e.GetPosition(tile); var delta=end-start;
            pointer=null; e.Pointer.Capture(null); e.Handled=true;
            if (delta.X*delta.X+delta.Y*delta.Y<25) { Run(()=>OpenLibraryAsset(path)); return; }
            if (_canvas.TryAssetDrop(e.GetPosition(_canvas),out var point)) Run(()=>InsertAssetReference(path,point));
        },RoutingStrategies.Tunnel);
        tile.PointerCaptureLost+=(_,_)=>pointer=null;
    }
}