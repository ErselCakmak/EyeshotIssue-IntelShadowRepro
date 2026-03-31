using devDept.Eyeshot;
using devDept.Eyeshot.Control;
using devDept.Eyeshot.Entities;
using devDept.Geometry;

namespace EyeshotIssue;

internal sealed class SampleSnapManager
{
    private const double SnapDistance = 18;

    private readonly List<Point3D> _candidatePoints = new();
    private Entity? _cachedEntity;

    public Point3D? FocusedPoint { get; private set; }

    public SampleMarkerPoint? Marker { get; private set; }

    public int SweepCount { get; private set; }

    public int CandidatePointCount { get; private set; }

    public int SnapGroupCount { get; private set; }

    public int ResolvedBlockReferenceCount { get; private set; }

    public int ResolvedBrepCount { get; private set; }

    public int ResolvedBrepEdgeCount { get; private set; }

    public bool UpdateSnapped(Design design, Entity? entity, System.Drawing.Point mousePosition, System.Drawing.Size viewportSize)
    {
        SweepCount++;

        if (!ReferenceEquals(entity, _cachedEntity))
        {
            _cachedEntity = entity;
            CollectSnapPoints(design, entity);
        }

        if (entity is null)
        {
            return ClearFocus();
        }

        var mouseScreenPos = new Point2D(mousePosition.X, viewportSize.Height - mousePosition.Y);
        var closestPoint = GetClosestPoint(design, mouseScreenPos);

        if (AreEqual(FocusedPoint, closestPoint))
        {
            return false;
        }

        FocusedPoint = closestPoint;
        Marker = closestPoint is null ? null : new SampleMarkerPoint(closestPoint);
        return true;
    }

    public void Reset()
    {
        SweepCount = 0;
        CandidatePointCount = 0;
        SnapGroupCount = 0;
        ResolvedBlockReferenceCount = 0;
        ResolvedBrepCount = 0;
        ResolvedBrepEdgeCount = 0;
        _cachedEntity = null;
        _candidatePoints.Clear();
        FocusedPoint = null;
        Marker = null;
    }

    public void InvalidateEntityCache()
    {
        _cachedEntity = null;
    }

    private void CollectSnapPoints(Design design, Entity? entity)
    {
        _candidatePoints.Clear();
        CandidatePointCount = 0;
        SnapGroupCount = 0;
        ResolvedBlockReferenceCount = 0;
        ResolvedBrepCount = 0;
        ResolvedBrepEdgeCount = 0;

        if (entity is null)
        {
            return;
        }

        if (entity is ISampleSnappable snappable)
        {
            AddSnapGroups(snappable.SnapPointGroups);
        }

        switch (entity)
        {
            case Brep brep:
                AddBrepSnapPoints((Brep)brep.Clone());
                break;

            case BlockReference blockReference:
                AddBlockReferenceSnapPoints(design, blockReference);
                break;

            case ICurve curve:
                AddCurveSnapPoints(curve);
                break;
        }

        CandidatePointCount = _candidatePoints.Count;
    }

    private void AddBlockReferenceSnapPoints(Design design, BlockReference blockReference)
    {
        ResolvedBlockReferenceCount++;

        AddPoint(blockReference.BoxMin);
        AddPoint(blockReference.BoxMax);
        AddPoint(new Point3D(blockReference.BoxMin.X, blockReference.BoxMin.Y, blockReference.BoxMax.Z));
        AddPoint(new Point3D(blockReference.BoxMin.X, blockReference.BoxMax.Y, blockReference.BoxMin.Z));
        AddPoint(new Point3D(blockReference.BoxMax.X, blockReference.BoxMin.Y, blockReference.BoxMin.Z));
        AddPoint(new Point3D(blockReference.BoxMin.X, blockReference.BoxMax.Y, blockReference.BoxMax.Z));
        AddPoint(new Point3D(blockReference.BoxMax.X, blockReference.BoxMax.Y, blockReference.BoxMin.Z));
        AddPoint(new Point3D(blockReference.BoxMax.X, blockReference.BoxMin.Y, blockReference.BoxMax.Z));

        if (!design.Blocks.TryGetValue(blockReference.BlockName, out Block? block))
        {
            return;
        }

        TraverseBlockEntities(design, block.Entities, blockReference.Transformation);
    }

    private void TraverseBlockEntities(Design design, IEnumerable<Entity> entities, Transformation accumulatedTransformation)
    {
        foreach (var entity in entities)
        {
            switch (entity)
            {
                case Brep brep:
                {
                    var clone = (Brep)brep.Clone();
                    clone.TransformBy(accumulatedTransformation);
                    AddBrepSnapPoints(clone);
                    break;
                }

                case ICurve curve:
                    AddCurveSnapPoints(curve, accumulatedTransformation);
                    break;

                case BlockReference nestedBlockReference:
                    ResolvedBlockReferenceCount++;

                    if (design.Blocks.TryGetValue(nestedBlockReference.BlockName, out Block? nestedBlock))
                    {
                        var nestedTransformation = accumulatedTransformation * nestedBlockReference.Transformation;
                        TraverseBlockEntities(design, nestedBlock.Entities, nestedTransformation);
                    }

                    break;
            }
        }
    }

    private void AddSnapGroups(IEnumerable<SampleSnapPointGroup> groups)
    {
        foreach (var group in groups)
        {
            SnapGroupCount++;

            foreach (var point in group.Points)
            {
                AddPoint(point);
            }
        }
    }

    private void AddBrepSnapPoints(Brep brep)
    {
        brep.Regen(0.1);
        ResolvedBrepCount++;

        foreach (var edge in brep.Edges)
        {
            ResolvedBrepEdgeCount++;
            AddCurveSnapPoints(edge.Curve);
        }
    }

    private void AddCurveSnapPoints(ICurve curve)
    {
        AddPoint(curve.StartPoint);
        AddPoint(curve.EndPoint);

        var interval = curve.Domain;
        AddPoint(curve.PointAt(interval.Mid));
    }

    private void AddCurveSnapPoints(ICurve curve, Transformation transformation)
    {
        var startPoint = (Point3D)curve.StartPoint.Clone();
        startPoint.TransformBy(transformation);
        AddPoint(startPoint);

        var endPoint = (Point3D)curve.EndPoint.Clone();
        endPoint.TransformBy(transformation);
        AddPoint(endPoint);

        var midPoint = curve.PointAt(curve.Domain.Mid);
        midPoint.TransformBy(transformation);
        AddPoint(midPoint);
    }

    private void AddPoint(Point3D point)
    {
        _candidatePoints.Add((Point3D)point.Clone());
    }

    private Point3D? GetClosestPoint(Design design, Point2D mouseScreenPos)
    {
        double minDistance = double.MaxValue;
        Point3D? closestPoint = null;

        foreach (var point in _candidatePoints)
        {
            var screenPoint = design.WorldToScreen(point);
            var distance = screenPoint.DistanceTo(mouseScreenPos);

            if (distance > SnapDistance)
            {
                continue;
            }

            if (distance < minDistance)
            {
                minDistance = distance;
                closestPoint = point;
            }
        }

        return closestPoint is null ? null : (Point3D)closestPoint.Clone();
    }

    private bool ClearFocus()
    {
        if (FocusedPoint is null && Marker is null)
        {
            return false;
        }

        FocusedPoint = null;
        Marker = null;
        return true;
    }

    private static bool AreEqual(Point3D? left, Point3D? right)
    {
        if (left is null && right is null)
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        const double tolerance = 0.001;

        return
            Math.Abs(left.X - right.X) < tolerance &&
            Math.Abs(left.Y - right.Y) < tolerance &&
            Math.Abs(left.Z - right.Z) < tolerance;
    }
}
