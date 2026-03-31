using devDept.Eyeshot;
using devDept.Eyeshot.Control;
using devDept.Eyeshot.Entities;
using devDept.Geometry;
using devDept.Graphics;

namespace EyeshotIssue;

public sealed class IssueDesign : Design
{
    private readonly SampleSnapManager _snapManager = new();
    private bool _snapSimulationEnabled = true;

    public bool SnapSimulationEnabled
    {
        get => _snapSimulationEnabled;
        set
        {
            if (_snapSimulationEnabled == value)
            {
                return;
            }

            _snapSimulationEnabled = value;

            if (!value)
            {
                _snapManager.Reset();
                TempEntityRefreshCount = 0;
                Invalidate();
            }
        }
    }

    public int SnapSweepCount => _snapManager.SweepCount;

    public int CandidatePointCount => _snapManager.CandidatePointCount;

    public int SnapGroupCount => _snapManager.SnapGroupCount;

    public int ResolvedBlockReferenceCount => _snapManager.ResolvedBlockReferenceCount;

    public int ResolvedBrepCount => _snapManager.ResolvedBrepCount;

    public int ResolvedBrepEdgeCount => _snapManager.ResolvedBrepEdgeCount;

    public int TempEntityRefreshCount { get; private set; }

    public Point3D? FocusedSnapPoint => _snapManager.FocusedPoint;

    public void ResetWorkloadCounters()
    {
        TempEntityRefreshCount = 0;
        _snapManager.Reset();
    }

    public void InvalidateSnapCache()
    {
        _snapManager.InvalidateEntityCache();
    }

    protected override void OnMouseMove(System.Windows.Input.MouseEventArgs e)
    {
        if (SnapSimulationEnabled)
        {
            var mousePosition = RenderContextUtility.ConvertPoint(GetMousePosition(e));
            SelectedItem? item = GetItemUnderMouseCursor(mousePosition, selectableOnly: false);

            if (_snapManager.UpdateSnapped(this, item?.Item as Entity, mousePosition, Size))
            {
                Refresh();
            }
        }

        base.OnMouseMove(e);
    }

    protected override void Draw3D(DrawSceneParams data)
    {
        TempEntities.Clear();

        if (SnapSimulationEnabled && _snapManager.Marker is not null)
        {
            _snapManager.Marker.Regen(1);
            TempEntities.Add(_snapManager.Marker);
            TempEntityRefreshCount++;
        }

        base.Draw3D(data);
    }
}
