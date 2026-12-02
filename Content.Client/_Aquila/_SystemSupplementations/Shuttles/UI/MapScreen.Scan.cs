using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Client.Shuttles.UI;

public sealed partial class MapScreen
{
    private int _scanTotal;
    private int _scanDone;
    private TimeSpan _scanElapsed;

    private readonly HashSet<BoxContainer> _dirtyMapHeadings = new();
    private bool _suppressMapSort;

    /// <summary>
    /// Включает только линию предпросмотра, без разрешения прыжка по клику.
    /// </summary>
    public void SetFTLPreview(bool active)
    {
        MapRadar.FtlPreview = active;
    }

    private bool ScanInProgress => _scanTotal > 0 && _pendingMapObjects.Count > 0;

    private void StartMapScan()
    {
        _scanTotal = _pendingMapObjects.Count;
        _scanDone = 0;
        _scanElapsed = TimeSpan.Zero;
        MapRadar.StartScan();
    }

    private void StopMapScan()
    {
        _scanTotal = 0;
        _scanDone = 0;
        _scanElapsed = TimeSpan.Zero;
        _dirtyMapHeadings.Clear();
        MapRadar.StopScan();
    }

    private void UpdateMapScan(FrameEventArgs args)
    {
        if (!ScanInProgress)
            return;

        _scanElapsed += TimeSpan.FromSeconds(args.DeltaSeconds);
        var durationSeconds = MapRadar.ScanWaveDuration.TotalSeconds;
        var targetProgress = durationSeconds > 0.0
            ? Math.Clamp((float) (_scanElapsed.TotalSeconds / durationSeconds), 0f, 1f)
            : 1f;
        var targetCount = Math.Min(_scanTotal, (int) MathF.Ceiling(_scanTotal * targetProgress));
        var batch = 0;
        _suppressMapSort = true;

        while (_scanDone < targetCount &&
               _pendingMapObjects.Count > 0 &&
               batch < 8)
        {
            var mapObj = _pendingMapObjects[^1];
            _pendingMapObjects.RemoveAt(_pendingMapObjects.Count - 1);
            AddMapObject(mapObj.mapId, mapObj.mapobj);
            _scanDone++;
            batch++;
        }

        _suppressMapSort = false;

        foreach (var heading in _dirtyMapHeadings)
            SortMapContents(heading);

        _dirtyMapHeadings.Clear();
    }

    private void SortMapContents(BoxContainer gridContents)
    {
        if (_suppressMapSort)
        {
            _dirtyMapHeadings.Add(gridContents);
            return;
        }

        if (gridContents.ChildCount <= 1)
            return;

        _sortChildren.Clear();

        foreach (var child in gridContents.Children)
        {
            DebugTools.Assert(_mapObjectControls.ContainsKey(child));
            _sortChildren.Add(child);
        }

        foreach (var child in _sortChildren)
        {
            child.Orphan();
        }

        _sortChildren.Sort((x, y) =>
        {
            var xText = _mapObjectControls[x];
            var yText = _mapObjectControls[y];

            return string.Compare(xText, yText, StringComparison.CurrentCultureIgnoreCase);
        });

        foreach (var control in _sortChildren)
        {
            gridContents.AddChild(control);
        }
    }
}
