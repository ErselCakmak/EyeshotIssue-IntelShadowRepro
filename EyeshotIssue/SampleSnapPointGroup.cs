using devDept.Geometry;

namespace EyeshotIssue;

internal interface ISampleSnappable
{
    List<SampleSnapPointGroup> SnapPointGroups { get; }
}

internal sealed class SampleSnapPointGroup
{
    public SampleSnapPointGroup()
    {
    }

    public SampleSnapPointGroup(IEnumerable<Point3D> points, string side = "center")
    {
        Points = points.Select(point => (Point3D)point.Clone()).ToList();
        Side = side;
    }

    public string Side { get; set; } = "center";

    public List<Point3D> Points { get; set; } = new();

    public int Count => Points.Count;

    public Point3D this[int index]
    {
        get => Points[index];
        set => Points[index] = value;
    }

    public void Add(Point3D point)
    {
        Points.Add(point);
    }

    public SampleSnapPointGroup Copy()
    {
        return new SampleSnapPointGroup(Points, Side);
    }
}

internal static class SampleSnapPointGroupExtensions
{
    public static List<SampleSnapPointGroup> Copy(this IEnumerable<SampleSnapPointGroup> groups)
    {
        return groups.Select(group => group.Copy()).ToList();
    }
}
