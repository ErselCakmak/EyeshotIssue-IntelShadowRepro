using devDept.Eyeshot;
using devDept.Eyeshot.Entities;
using devDept.Geometry;

namespace EyeshotIssue;

internal sealed class SampleMarkerPoint : devDept.Eyeshot.Entities.Point
{
    private const int DefaultSize = 10;

    public SampleMarkerPoint(Point3D point, bool active = false)
        : base(point, DefaultSize)
    {
        ColorMethod = colorMethodType.byEntity;
        Color = active ? System.Drawing.Color.Yellow : System.Drawing.Color.Cyan;
    }
}
