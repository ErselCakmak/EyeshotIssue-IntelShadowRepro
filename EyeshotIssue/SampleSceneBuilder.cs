using devDept;
using devDept.Eyeshot;
using devDept.Eyeshot.Control;
using devDept.Eyeshot.Entities;
using devDept.Geometry;
using DrawingColor = System.Drawing.Color;

namespace EyeshotIssue;

internal static class SampleSceneBuilder
{
    private const string HandleBlockName = "SampleHandle";
    private const string ConnectorBlockName = "SampleConnector";
    private const string LeftDoorBlockName = "SampleDoorLeft";
    private const string RightDoorBlockName = "SampleDoorRight";
    private const string ModuleBlockName = "SampleCabinetModule";

    private const double ModuleWidth = 900;
    private const double ModuleDepth = 580;
    private const double ModuleHeight = 760;
    private const double PanelThickness = 18;
    private const double DoorThickness = 18;
    private const double DoorGap = 4;
    private const double ShelfOffset = 26;
    private const double DoorWidth = (ModuleWidth - (2 * PanelThickness) - DoorGap) / 2;
    private const double DoorHeight = ModuleHeight - (2 * PanelThickness);

    private const int DenseSceneInsertCount = 8;
    private const int AppendBatchInsertCount = 4;

    private const double SceneOffsetX = -1900;
    private const double SceneOffsetY = -850;
    private const double SceneOffsetZ = 0;

    private static readonly DrawingColor FloorColor = DrawingColor.FromArgb(231, 235, 239);
    private static readonly DrawingColor WallColor = DrawingColor.FromArgb(244, 242, 237);
    private static readonly DrawingColor PanelColor = DrawingColor.FromArgb(209, 190, 165);
    private static readonly DrawingColor ShelfColor = DrawingColor.FromArgb(194, 175, 151);
    private static readonly DrawingColor BackColor = DrawingColor.FromArgb(176, 165, 148);
    private static readonly DrawingColor DoorColor = DrawingColor.FromArgb(235, 223, 210);
    private static readonly DrawingColor HandleColor = DrawingColor.FromArgb(66, 73, 83);
    private static readonly DrawingColor ConnectorColor = DrawingColor.FromArgb(143, 158, 176);
    private static readonly DrawingColor PlinthColor = DrawingColor.FromArgb(101, 91, 82);

    public static SceneBuildResult Build(Design design, ScenePreset preset)
    {
        design.Clear();
        design.RootBlock.Units = linearUnitsType.Millimeters;

        EnsureLibraryBlocks(design);
        AddRoomEnvelope(design);

        string description = preset switch
        {
            ScenePreset.DenseBrepInserts => BuildDenseBrepInsertScene(design),
            ScenePreset.SingleBrepInsert => BuildSingleBrepInsertScene(design),
            ScenePreset.ExplodedBreps => BuildExplodedBrepsScene(design),
            _ => throw new ArgumentOutOfRangeException(nameof(preset), preset, null)
        };

        design.Entities.Regen();
        return InspectCurrent(design, preset.ToDisplayName(), description);
    }

    public static int AppendInsertBatch(Design design)
    {
        EnsureLibraryBlocks(design);

        var existingInsertCount = design.Entities.OfType<SampleInsertReference>().Count();
        var placements = CreatePlacements(existingInsertCount, AppendBatchInsertCount);

        foreach (var placement in placements)
        {
            design.Entities.Add(CreateModuleInsert(design, placement));
        }

        design.Entities.Regen();
        return placements.Count;
    }

    public static SceneBuildResult InspectCurrent(Design design, string displayName, string description)
    {
        var inserts = design.Entities.OfType<SampleInsertReference>().Count();
        var topLevelBreps = design.Entities.OfType<Brep>().Count();
        var snapGroups = design.Entities.OfType<ISampleSnappable>().Sum(entity => entity.SnapPointGroups.Count);
        var snapPoints = design.Entities.OfType<ISampleSnappable>().Sum(entity => entity.SnapPointGroups.Sum(group => group.Count));

        return new SceneBuildResult(
            displayName,
            description,
            design.Entities.Count,
            design.Blocks.Count,
            inserts,
            topLevelBreps,
            snapGroups,
            snapPoints);
    }

    private static string BuildDenseBrepInsertScene(Design design)
    {
        foreach (var placement in CreatePlacements(0, DenseSceneInsertCount))
        {
            design.Entities.Add(CreateModuleInsert(design, placement));
        }

        return "Nested cabinet inserts built from BRep-heavy blocks, snap groups, and recursive block references.";
    }

    private static string BuildSingleBrepInsertScene(Design design)
    {
        foreach (var placement in CreatePlacements(0, 1))
        {
            design.Entities.Add(CreateModuleInsert(design, placement));
        }

        return "Single insert version of the cabinet module with the same BRep and snap-group structure.";
    }

    private static string BuildExplodedBrepsScene(Design design)
    {
        foreach (var placement in CreatePlacements(0, DenseSceneInsertCount))
        {
            var insert = CreateModuleInsert(design, placement);

            foreach (var entity in ExplodeInsert(design, insert))
            {
                design.Entities.Add(entity);
            }
        }

        return "Direct BRep comparison scene where the same module content is exploded out of BlockReference inserts.";
    }

    private static void AddRoomEnvelope(Design design)
    {
        design.Entities.Add(CreatePlacedBrepBox(5200, 3400, 40, FloorColor, SceneOffsetX - 280, SceneOffsetY - 260, -40));
        design.Entities.Add(CreatePlacedBrepBox(5200, 60, 2200, WallColor, SceneOffsetX - 280, SceneOffsetY - 320, 0));
        design.Entities.Add(CreatePlacedBrepBox(60, 3400, 2200, WallColor, SceneOffsetX - 340, SceneOffsetY - 260, 0));
        design.Entities.Add(CreatePlacedBrepBox(5200, 80, 120, PlinthColor, SceneOffsetX - 280, SceneOffsetY + 3040, 0));
    }

    private static void EnsureLibraryBlocks(Design design)
    {
        AddBlockIfMissing(design, CreateHandleBlock());
        AddBlockIfMissing(design, CreateConnectorBlock());
        AddBlockIfMissing(design, CreateDoorBlock(LeftDoorBlockName, true));
        AddBlockIfMissing(design, CreateDoorBlock(RightDoorBlockName, false));
        AddBlockIfMissing(design, CreateModuleBlock());
    }

    private static void AddBlockIfMissing(Design design, Block block)
    {
        if (!design.Blocks.Contains(block.Name))
        {
            design.Blocks.Add(block);
        }
    }

    private static SampleInsertReference CreateModuleInsert(Design design, ModulePlacement placement)
    {
        if (!design.Blocks.TryGetValue(ModuleBlockName, out Block? moduleBlock))
        {
            throw new InvalidOperationException("Module block must be created before inserts are instantiated.");
        }

        var insert = new SampleInsertReference(ModuleBlockName);

        if (moduleBlock.CustomData is IEnumerable<SampleSnapPointGroup> snapGroups)
        {
            insert.SnapPointGroups = snapGroups.Copy();
        }

        if (Math.Abs(placement.RotationDegrees) > double.Epsilon)
        {
            insert.TransformBy(Transformation.CreateRotation(Utility.DegToRad(placement.RotationDegrees), Vector3D.AxisZ, Point3D.Origin));
        }

        insert.TransformBy(
            Transformation.CreateTranslation(
                placement.X + SceneOffsetX,
                placement.Y + SceneOffsetY,
                placement.Z + SceneOffsetZ));

        return insert;
    }

    private static IEnumerable<Entity> ExplodeInsert(Design design, SampleInsertReference insert)
    {
        var exploded = new List<Entity>();

        if (!design.Blocks.TryGetValue(insert.BlockName, out Block? block))
        {
            return exploded;
        }

        AppendExplodedEntities(design, block.Entities, insert.Transformation, exploded);
        return exploded;
    }

    private static void AppendExplodedEntities(Design design, IEnumerable<Entity> entities, Transformation accumulatedTransformation, ICollection<Entity> output)
    {
        foreach (var entity in entities)
        {
            if (entity is BlockReference blockReference)
            {
                if (design.Blocks.TryGetValue(blockReference.BlockName, out Block? block))
                {
                    var nestedTransformation = accumulatedTransformation * blockReference.Transformation;
                    AppendExplodedEntities(design, block.Entities, nestedTransformation, output);
                }

                continue;
            }

            var clone = (Entity)entity.Clone();
            clone.TransformBy(accumulatedTransformation);
            output.Add(clone);
        }
    }

    private static IReadOnlyList<ModulePlacement> CreatePlacements(int startIndex, int count)
    {
        var placements = new List<ModulePlacement>(count);

        for (var i = 0; i < count; i++)
        {
            var index = startIndex + i;
            var column = index % 4;
            var row = index / 4;

            var x = column * (ModuleWidth + 180);
            var y = row * (ModuleDepth + 260);
            var rotationDegrees = (row + column) % 2 == 0 ? 0 : 180;

            placements.Add(new ModulePlacement(x, y, 0, rotationDegrees));
        }

        return placements;
    }

    private static Block CreateHandleBlock()
    {
        var handleBlock = new Block(HandleBlockName);

        handleBlock.Entities.Add(CreatePlacedBrepBox(112, 12, 12, HandleColor, -56, -6, 0));
        handleBlock.Entities.Add(CreatePlacedBrepBox(12, 24, 24, HandleColor, -50, -12, -6));
        handleBlock.Entities.Add(CreatePlacedBrepBox(12, 24, 24, HandleColor, 38, -12, -6));

        return handleBlock;
    }

    private static Block CreateConnectorBlock()
    {
        var connectorBlock = new Block(ConnectorBlockName);

        connectorBlock.Entities.Add(CreatePlacedBrepBox(18, 18, 18, ConnectorColor, -9, -9, 0));
        connectorBlock.Entities.Add(CreatePlacedBrepBox(8, 8, 12, HandleColor, -4, -4, -10));

        return connectorBlock;
    }

    private static Block CreateDoorBlock(string blockName, bool isLeftDoor)
    {
        var doorBlock = new Block(blockName);
        var handleX = isLeftDoor ? DoorWidth - 72 : 72;
        var connectorX = isLeftDoor ? DoorWidth - 48 : 48;

        doorBlock.Entities.Add(CreatePlacedBrepBox(DoorWidth, DoorThickness, DoorHeight, DoorColor, 0, -DoorThickness - 2, 0));
        doorBlock.Entities.Add(CreatePlacedBrepBox(DoorWidth - 34, 8, 80, DoorColor, 17, -DoorThickness - 6, 120));
        doorBlock.Entities.Add(new BlockReference(handleX, -DoorThickness - 24, DoorHeight / 2, HandleBlockName, 0));
        doorBlock.Entities.Add(new BlockReference(connectorX, 32, 110, ConnectorBlockName, 0));
        doorBlock.Entities.Add(new BlockReference(connectorX, 32, DoorHeight - 110, ConnectorBlockName, 0));

        return doorBlock;
    }

    private static Block CreateModuleBlock()
    {
        var moduleBlock = new Block(ModuleBlockName)
        {
            CustomData = CreateModuleSnapGroups()
        };

        foreach (var entity in CreateModuleShell())
        {
            moduleBlock.Entities.Add(entity);
        }

        foreach (var entity in CreateModuleShelves())
        {
            moduleBlock.Entities.Add(entity);
        }

        moduleBlock.Entities.Add(new BlockReference(PanelThickness, 0, PanelThickness, LeftDoorBlockName, 0));
        moduleBlock.Entities.Add(new BlockReference(PanelThickness + DoorWidth + DoorGap, 0, PanelThickness, RightDoorBlockName, 0));

        foreach (var connectorReference in CreateModuleConnectorReferences())
        {
            moduleBlock.Entities.Add(connectorReference);
        }

        return moduleBlock;
    }

    private static IEnumerable<Entity> CreateModuleShell()
    {
        yield return CreatePlacedBrepBox(PanelThickness, ModuleDepth, ModuleHeight, PanelColor, 0, 0, 0);
        yield return CreatePlacedBrepBox(PanelThickness, ModuleDepth, ModuleHeight, PanelColor, ModuleWidth - PanelThickness, 0, 0);
        yield return CreatePlacedBrepBox(ModuleWidth - (2 * PanelThickness), ModuleDepth, PanelThickness, PanelColor, PanelThickness, 0, 0);
        yield return CreatePlacedBrepBox(ModuleWidth - (2 * PanelThickness), ModuleDepth, PanelThickness, PanelColor, PanelThickness, 0, ModuleHeight - PanelThickness);
        yield return CreatePlacedBrepBox(ModuleWidth, 8, ModuleHeight - 70, BackColor, 0, ModuleDepth - 8, 35);
        yield return CreatePlacedBrepBox(ModuleWidth, 24, 90, PlinthColor, 0, 0, 0);
        yield return CreatePlacedBrepBox(ModuleWidth, 24, 40, PlinthColor, 0, ModuleDepth - 24, 0);
    }

    private static IEnumerable<Entity> CreateModuleShelves()
    {
        var shelfDepth = ModuleDepth - 56;
        var shelfWidth = ModuleWidth - (2 * PanelThickness) - (2 * ShelfOffset);

        yield return CreatePlacedBrepBox(shelfWidth, shelfDepth, PanelThickness, ShelfColor, PanelThickness + ShelfOffset, 18, 185);
        yield return CreatePlacedBrepBox(shelfWidth, shelfDepth, PanelThickness, ShelfColor, PanelThickness + ShelfOffset, 18, 370);
        yield return CreatePlacedBrepBox(shelfWidth, shelfDepth, PanelThickness, ShelfColor, PanelThickness + ShelfOffset, 18, 555);
        yield return CreatePlacedBrepBox(PanelThickness, ModuleDepth - 16, ModuleHeight - 180, ShelfColor, (ModuleWidth / 2) - (PanelThickness / 2), 0, 90);
    }

    private static IEnumerable<BlockReference> CreateModuleConnectorReferences()
    {
        double[] xPositions =
        {
            PanelThickness + 6,
            ModuleWidth - PanelThickness - 24
        };

        double[] yPositions =
        {
            44,
            180,
            ModuleDepth - 70
        };

        double[] zPositions =
        {
            110,
            250,
            390,
            530,
            650
        };

        foreach (var x in xPositions)
        {
            foreach (var y in yPositions)
            {
                foreach (var z in zPositions)
                {
                    yield return new BlockReference(x, y, z, ConnectorBlockName, 0);
                }
            }
        }
    }

    private static List<SampleSnapPointGroup> CreateModuleSnapGroups()
    {
        var mainBody = Brep.CreateBox(ModuleWidth, ModuleDepth, ModuleHeight);
        mainBody.Regen(0.1);

        var leftGroup = new SampleSnapPointGroup
        {
            Side = "left"
        };
        foreach (var index in new[] { 7, 4, 3, 0 })
        {
            leftGroup.Add(mainBody.Vertices[index]);
        }

        var rightGroup = new SampleSnapPointGroup
        {
            Side = "right"
        };
        foreach (var index in new[] { 6, 5, 2, 1 })
        {
            rightGroup.Add(mainBody.Vertices[index]);
        }

        var topGroup = new SampleSnapPointGroup
        {
            Side = "top"
        };
        foreach (var index in new[] { 4, 5, 6, 7 })
        {
            topGroup.Add(mainBody.Vertices[index]);
        }

        var bottomGroup = new SampleSnapPointGroup
        {
            Side = "bottom"
        };
        foreach (var index in new[] { 0, 1, 2, 3 })
        {
            bottomGroup.Add(mainBody.Vertices[index]);
        }

        return new List<SampleSnapPointGroup> { leftGroup, rightGroup, topGroup, bottomGroup };
    }

    private static Brep CreatePlacedBrepBox(double width, double depth, double height, DrawingColor color, double x, double y, double z)
    {
        var brep = Brep.CreateBox(width, depth, height);
        brep.ColorMethod = colorMethodType.byEntity;
        brep.Color = color;
        brep.TransformBy(Transformation.CreateTranslation(x, y, z));
        return brep;
    }
}

internal sealed record SceneBuildResult(
    string DisplayName,
    string Description,
    int TopLevelEntities,
    int BlockDefinitions,
    int InsertInstances,
    int TopLevelBreps,
    int SnapGroups,
    int SnapPoints);

internal readonly record struct ModulePlacement(double X, double Y, double Z, double RotationDegrees);
