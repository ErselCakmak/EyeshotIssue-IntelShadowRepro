using devDept.Eyeshot.Entities;
using devDept.Geometry;

namespace EyeshotIssue;

internal sealed class SampleInsertReference : BlockReference, ISampleSnappable
{
    public SampleInsertReference(string blockName)
        : base(blockName)
    {
    }

    private SampleInsertReference(BlockReference blockReference, bool keepTessellation = false)
        : base(blockReference, keepTessellation)
    {
    }

    public List<SampleSnapPointGroup> SnapPointGroups { get; set; } = new();

    public override object Clone()
    {
        var clone = new SampleInsertReference(this);
        CopyTo(clone);
        return clone;
    }

    public override object CloneWithTessellation()
    {
        var clone = new SampleInsertReference(this, RegenMode != regenType.RegenAndCompile);
        CopyTo(clone);
        return clone;
    }

    public override void TransformBy(Transformation transformation)
    {
        base.TransformBy(transformation);

        foreach (var group in SnapPointGroups)
        {
            for (var i = 0; i < group.Count; i++)
            {
                group[i] = transformation * group[i];
            }
        }
    }

    private void CopyTo(SampleInsertReference clone)
    {
        clone.SnapPointGroups = SnapPointGroups.Copy();
    }
}
