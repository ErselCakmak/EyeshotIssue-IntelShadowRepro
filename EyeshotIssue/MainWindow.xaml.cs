using devDept;
using devDept.Eyeshot;
using devDept.Eyeshot.Control;
using devDept.Eyeshot.Entities;
using devDept.Geometry;
using devDept.Graphics;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace EyeshotIssue;

public partial class MainWindow : Window
{
    private readonly DispatcherTimer _memoryTimer;
    private readonly Stopwatch _sessionStopwatch = Stopwatch.StartNew();
    private bool _ignoreShadowModeChange;

    private ScenePreset? _currentPreset;
    private int _viewChangedCount;
    private int _cameraMoveCount;
    private long _observedPeakWorkingSet;
    private long _observedPeakPrivateBytes;
    private long _lastLoggedWorkingSetPeak;
    private bool _initialSceneLoaded;

    public MainWindow()
    {
        InitializeComponent();

        ConfigureViewport();
        HookViewportEvents();

        _memoryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(1)
        };
        _memoryTimer.Tick += (_, _) => UpdateMemoryStats();
        _memoryTimer.Start();

        ContentRendered += MainWindow_ContentRendered;
        Closed += (_, _) => _memoryTimer.Stop();
    }

    private void MainWindow_ContentRendered(object? sender, EventArgs e)
    {
        if (_initialSceneLoaded)
        {
            return;
        }

        _initialSceneLoaded = true;
        Dispatcher.BeginInvoke(
            new Action(() => BuildScene(ScenePreset.DenseBrepInserts)),
            DispatcherPriority.ContextIdle);
    }

    private void ConfigureViewport()
    {
        design1.ActiveViewport.Camera.ProjectionMode = projectionType.Orthographic;
        design1.ActiveViewport.Rotate.RotationMode = rotationType.Turntable;
        design1.ActiveViewport.Grid.Step = 10;
        design1.ActiveViewport.ShowVertices = false;
        design1.ActiveViewport.DisplayMode = displayType.Rendered;

        design1.Light1.Type = lightType.Directional;
        design1.Light1.Active = true;
        design1.Light1.Color = System.Drawing.Color.LightGray;
        design1.Light1.Direction = new Vector3D(1, 1.9, -2);
        design1.Light1.Stationary = false;
        design1.Light1.YieldShadow = true;
        design1.EnableAmbientOcclusion = true;
        design1.Light2.Active = false;
        design1.Light3.Active = false;
        design1.Light4.Active = false;
        design1.Light5.Active = false;
        design1.Light6.Active = false;
        design1.Light7.Active = false;
        design1.Light8.Active = false;

        // rendered view defaults
        design1.Rendered.PlanarReflections = true;
        design1.Rendered.SilhouetteThickness = 0;
        design1.Rendered.SilhouettesDrawingMode = silhouettesDrawingType.Never;
        design1.Rendered.PlanarReflectionsIntensity = 0.5F;
        design1.Rendered.EdgeColorMethod = edgeColorMethodType.SingleColor;

        design1.Rendered.ShadowMode = shadowType.None;

        design1.Rendered.RealisticShadowQuality = realisticShadowQualityType.Low;

        design1.Rendered.EdgeColor = Color.FromArgb(56, 62, 66);
        design1.Rendered.ShowEdges = true;
        design1.Rendered.EnvironmentMapping = true;

        // hiddenlines view defaults
        design1.HiddenLines.EdgeColorMethod = edgeColorMethodType.SingleColor;
        design1.HiddenLines.EdgeColor = Color.FromArgb(56, 62, 66);
        design1.HiddenLines.ShowEdges = true;
        design1.HiddenLines.SilhouettesDrawingMode = silhouettesDrawingType.Never;

        // wireframe defaults
        design1.Wireframe.EdgeThickness = 1.0f;
        //design1.Wireframe.EdgeColorMethod = edgeColorMethodType.SingleColor;
        //design1.Wireframe.EdgeColor = Color.Black;

        // other defaults
        design1.SelectionFilterMode = selectionFilterType.Entity;
        design1.AccurateTransparency = false;
        design1.ShowNormals = false;
        design1.OrientationMode = orientationType.UpAxisZ;
        design1.AskForAntiAliasing = true;
        design1.AntiAliasing = true;
        design1.AskForHardwareAcceleration = true;
        design1.ActiveViewport.Rotate.Speed = 0.3;
        design1.ActiveViewport.Zoom.Speed = 0.5;
        design1.ActiveViewport.Rotate.RotationCenter = rotationCenterType.CursorLocation;
        design1.MagnifyingGlass.Factor = 10;
        design1.MagnifyingGlass.Size = new System.Drawing.Size(500, 500);
        design1.OriginSymbol.Visible = false;
        design1.Grid.Visible = true;
        design1.Grid.Min = new Point2D(-2500, -2500);
        design1.Grid.Max = new Point2D(2500, 2500);
        design1.Grid.Step = 100;
        design1.Selection.Color = Color.FromArgb(0, Color.Red);
        design1.ProgressBar.Visible = false;

        SyncShadowModeSelection(shadowType.None);
    }

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        if (e.ChangedButton == System.Windows.Input.MouseButton.Right)
        {
            base.OnMouseDown(e);
            return;
        }
        var mousePosition = RenderContextUtility.ConvertPoint(design1.GetMousePosition(e));
        var entityIndex = design1.GetEntityUnderMouseCursor(mousePosition);

        // left mouse click
        if (e.ChangedButton == System.Windows.Input.MouseButton.Left && design1.ObjectManipulator.Visible == false && !design1.ActiveViewport.ToolBar.Contains(RenderContextUtility.ConvertPoint(design1.GetMousePosition(e))))
        {
            if (entityIndex > -1)
            {
                // Check if the Shift key is pressed for multiple selection
                if ((Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift)
                {
                    // Add to selection if Shift is pressed
                    if (entityIndex < design1.Entities.Count())
                        design1.Entities[entityIndex].Selected = !design1.Entities[entityIndex].Selected;
                }
                else
                {
                    // Normal selection behavior (clears previous selection)
                    ClearSelection();
                    if (entityIndex < design1.Entities.Count())
                        design1.Entities[entityIndex].Selected = true;
                }

                design1.Invalidate();
            }
            else
            {
                // If clicked on a blank space, clear all selections
                ClearSelection();
                design1.Invalidate();
            }
        }
    }

    public void ClearSelection()
    {
        for (int i = design1.Entities.Count - 1; i > -1; i--)
        {
            Entity ent = design1.Entities[i];
            if (ent.Selected)
            {
                ent.SetSelection(false);
            }
        }
    }

    private void HookViewportEvents()
    {
        design1.ViewChanged += (_, _) =>
        {
            _viewChangedCount++;
            UpdateInteractionText();
        };

        design1.CameraMoveBegin += (_, _) =>
        {
            _cameraMoveCount++;
            UpdateInteractionText();
        };

        design1.CameraMoveEnd += (_, _) => UpdateInteractionText();
    }

    private void BuildScene(ScenePreset preset)
    {
        try
        {
            Cursor = System.Windows.Input.Cursors.Wait;

            design1.ResetWorkloadCounters();
            design1.InvalidateSnapCache();

            var result = SampleSceneBuilder.Build(design1, preset);

            _currentPreset = preset;
            ResetInteractionCounters();
            ResetObservedPeaks(logAction: false);

            ApplyDefaultView();

            RefreshSceneDetails(result);

            AppendLog(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Loaded '{result.DisplayName}' with {result.TopLevelEntities} entities, {result.TopLevelBreps} top-level BReps, {result.BlockDefinitions} blocks and {result.InsertInstances} insert instances."));

            UpdateInteractionText();
            UpdateWorkloadText();
            UpdateMemoryStats(forceLogPeak: false);
        }
        finally
        {
            Cursor = null;
        }
    }

    private void RefreshSceneDetails(SceneBuildResult result)
    {
        CurrentSceneTextBlock.Text = result.DisplayName;
        SceneDescriptionTextBlock.Text = result.Description;
        SceneCountsTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Top-level entities: {result.TopLevelEntities} | Top-level BReps: {result.TopLevelBreps} | Blocks: {result.BlockDefinitions} | Inserts: {result.InsertInstances}");
        RendererTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Renderer: {design1.Renderer} | Display mode: {design1.ActiveViewport.DisplayMode} | Shadow: {design1.Rendered.ShadowMode} | Units: {design1.RootBlock.Units} | Scene snap groups: {result.SnapGroups} | Scene snap points: {result.SnapPoints}");
    }

    private void ResetInteractionCounters()
    {
        _viewChangedCount = 0;
        _cameraMoveCount = 0;
        UpdateInteractionText();
    }

    private void ResetObservedPeaks(bool logAction = true)
    {
        _observedPeakWorkingSet = 0;
        _observedPeakPrivateBytes = 0;
        _lastLoggedWorkingSetPeak = 0;
        UpdateMemoryStats(forceLogPeak: false);

        if (logAction)
        {
            AppendLog("Observed peaks were reset.");
        }
    }

    private void UpdateInteractionText()
    {
        InteractionTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Scene preset: {_currentPreset?.ToDisplayName() ?? "None"} | Camera moves: {_cameraMoveCount} | View changes: {_viewChangedCount}");
    }

    private void UpdateWorkloadText()
    {
        SnapStatusTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Snap simulation: {(design1.SnapSimulationEnabled ? "On" : "Off")} | Focused point: {FormatPoint(design1.FocusedSnapPoint)}");
        SnapCountersTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Snap sweeps: {design1.SnapSweepCount} | Candidate points: {design1.CandidatePointCount} | Snap groups: {design1.SnapGroupCount} | Nested block refs: {design1.ResolvedBlockReferenceCount} | Nested BReps: {design1.ResolvedBrepCount} | BRep edges: {design1.ResolvedBrepEdgeCount} | Temp entities rebuilt: {design1.TempEntityRefreshCount}");
    }

    private void UpdateMemoryStats(bool forceLogPeak = false)
    {
        using var process = Process.GetCurrentProcess();
        process.Refresh();

        var workingSet = process.WorkingSet64;
        var privateBytes = process.PrivateMemorySize64;
        var managedHeap = GC.GetTotalMemory(forceFullCollection: false);

        if (workingSet > _observedPeakWorkingSet)
        {
            _observedPeakWorkingSet = workingSet;
        }

        if (privateBytes > _observedPeakPrivateBytes)
        {
            _observedPeakPrivateBytes = privateBytes;
        }

        WorkingSetTextBlock.Text = FormatBytes(workingSet);
        PrivateBytesTextBlock.Text = FormatBytes(privateBytes);
        ManagedHeapTextBlock.Text = FormatBytes(managedHeap);
        PeakWorkingSetTextBlock.Text = FormatBytes(_observedPeakWorkingSet);
        PeakPrivateBytesTextBlock.Text = FormatBytes(_observedPeakPrivateBytes);
        CollectionTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"GC collections: gen0={GC.CollectionCount(0)} gen1={GC.CollectionCount(1)} gen2={GC.CollectionCount(2)}");
        UptimeTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Uptime: {_sessionStopwatch.Elapsed:hh\\:mm\\:ss} | PID: {Environment.ProcessId}");
        UpdateWorkloadText();

        const long logThreshold = 32L * 1024L * 1024L;
        if (forceLogPeak || _observedPeakWorkingSet >= _lastLoggedWorkingSetPeak + logThreshold)
        {
            _lastLoggedWorkingSetPeak = _observedPeakWorkingSet;
            AppendLog(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Memory peak updated. Working set={FormatBytes(_observedPeakWorkingSet)}, private bytes={FormatBytes(_observedPeakPrivateBytes)}."));
        }
    }

    private static string FormatBytes(long value)
    {
        const double kilo = 1024d;
        const double mega = kilo * 1024d;
        const double giga = mega * 1024d;

        return value switch
        {
            >= (long)giga => string.Create(CultureInfo.InvariantCulture, $"{value / giga:0.00} GB"),
            >= (long)mega => string.Create(CultureInfo.InvariantCulture, $"{value / mega:0.00} MB"),
            >= (long)kilo => string.Create(CultureInfo.InvariantCulture, $"{value / kilo:0.00} KB"),
            _ => string.Create(CultureInfo.InvariantCulture, $"{value} B")
        };
    }

    private static string FormatPoint(devDept.Geometry.Point3D? point)
    {
        if (point is null)
        {
            return "-";
        }

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{point.X:0.0}, {point.Y:0.0}, {point.Z:0.0}");
    }

    private void AppendLog(string message)
    {
        var timestamp = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        EventLogTextBox.AppendText($"[{timestamp}] {message}{Environment.NewLine}");
        EventLogTextBox.ScrollToEnd();
    }

    private void ApplyShadowMode(shadowType shadowMode, bool logChange = true)
    {
        design1.Rendered.ShadowMode = shadowMode;
        design1.Invalidate();

        SyncShadowModeSelection(shadowMode);
        ShadowModeStatusTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Current shadow mode: {design1.Rendered.ShadowMode}");

        if (logChange)
        {
            AppendLog(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Shadow mode changed to {design1.Rendered.ShadowMode}."));
        }
    }

    private void SyncShadowModeSelection(shadowType shadowMode)
    {
        _ignoreShadowModeChange = true;
        NoneShadowRadioButton.IsChecked = shadowMode == shadowType.None;
        RealisticShadowRadioButton.IsChecked = shadowMode == shadowType.Realistic;
        _ignoreShadowModeChange = false;

        ShadowModeStatusTextBlock.Text =
            string.Create(
                CultureInfo.InvariantCulture,
                $"Current shadow mode: {shadowMode}");
    }

    private void ApplyDefaultView()
    {
        ApplyView(viewType.Trimetric, focus: true);
    }

    private void ApplyView(viewType view, bool focus = false)
    {
        try
        {
            design1.SetView(view, true, false);
            design1.Invalidate();

            if (focus)
            {
                design1.Focus();
            }
        }
        catch (EyeshotException ex) when (ex.Message.Contains("handle", StringComparison.OrdinalIgnoreCase))
        {
            Dispatcher.BeginInvoke(
                new Action(() =>
                {
                    design1.SetView(view, true, false);
                    design1.Invalidate();

                    if (focus)
                    {
                        design1.Focus();
                    }
                }),
                DispatcherPriority.ContextIdle);
        }
    }

    private void ResetPeaksButton_OnClick(object sender, RoutedEventArgs e)
    {
        ResetObservedPeaks();
    }

    private void ForceGcButton_OnClick(object sender, RoutedEventArgs e)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        UpdateMemoryStats(forceLogPeak: true);
        AppendLog("Forced a full garbage collection.");
    }

    private void ClearLogButton_OnClick(object sender, RoutedEventArgs e)
    {
        EventLogTextBox.Clear();
        AppendLog("Session log cleared.");
    }

    private void SnapSimulationCheckBox_OnChanged(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        design1.SnapSimulationEnabled = SnapSimulationCheckBox.IsChecked == true;
        design1.ResetWorkloadCounters();
        UpdateWorkloadText();
        design1.Invalidate();

        AppendLog(design1.SnapSimulationEnabled
            ? "Snap simulation enabled."
            : "Snap simulation disabled.");
    }

    private void ResetWorkloadButton_OnClick(object sender, RoutedEventArgs e)
    {
        design1.ResetWorkloadCounters();
        UpdateWorkloadText();
        AppendLog("Snap workload counters were reset.");
    }

    private void ShadowModeRadioButton_OnChecked(object sender, RoutedEventArgs e)
    {
        if (_ignoreShadowModeChange || !IsLoaded || sender is not System.Windows.Controls.RadioButton radioButton || radioButton.IsChecked != true)
        {
            return;
        }

        var shadowMode = ReferenceEquals(radioButton, RealisticShadowRadioButton)
            ? shadowType.Realistic
            : shadowType.None;

        ApplyShadowMode(shadowMode);
        UpdateMemoryStats(forceLogPeak: false);
    }
}
