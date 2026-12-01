using System;
using System.Numerics;
using Glasswork;
using Glasswork.Backend.Preview;
using Mountbook.Views;

namespace Mountbook.Previews;

/// <summary>
/// The table with the pointer resting on a rare share's mark, so the tooltip that repeats the share in words is
/// in a golden instead of only reachable by hand.
/// </summary>
/// <remarks>
/// <para>
/// This is the second half of the gap the 2026-11-02 section recorded ("the mark's ink under a light Look ... and
/// the tooltip hover, which the client refused this run"). <c>goldens/light-table.png</c> closed the first half;
/// the hover path - <c>ImGui.IsWindowHovered() &amp;&amp; ImGui.IsMouseHoveringRect(mark)</c> in
/// <see cref="MountbookView"/>'s rarity cell - had no image at all, so a mark whose rect drifted off its digits
/// would keep every scene green while the tooltip opened somewhere else or nowhere.
/// </para>
/// <para>
/// The state is <see cref="TablePreview.CreateTableState"/>'s, at the same window size, so a diff against
/// <c>table.png</c> can only be the hover: a lit mark under the pointer and the tooltip itself.
/// </para>
/// <para>
/// The pointer is moved onto the mark and left there, with two hundred idle frames after it. ImGui opens a
/// tooltip on the frame after the item is hovered and the frame captured is the run's last, so the wait is
/// slack, not timing: no spring, timers or clock is being raced.
/// </para>
/// </remarks>
public sealed class MarkHoverPreview : PreviewScene
{
    /// <summary>
    /// The middle of Astrope's mark in the Owners column, in logical units from the window's top left corner.
    /// </summary>
    /// <remarks>
    /// Measured from the golden this scene commits - the mark's fill spans x 470..498 and y 441..465 inside the
    /// 1040x660 window, with the image carrying a 24 px backdrop margin on each side - and not from a
    /// <c>--scene</c> render, which draws in the system face: the mark's left edge follows the width of the
    /// share's own digits, so the wider system font starts it a dozen pixels earlier. Astrope is the first row
    /// the catalogue marks (0.5%), so a change that moves the table's second row moves this point; the image
    /// then shows a tooltip over the wrong row, which is the failure this scene exists to catch.
    /// </remarks>
    private static readonly Vector2 AstropeMark = new(455f, 453f);

    private readonly MountbookView view = new();

    private readonly MountViewState state = TablePreview.CreateTableState();

    /// <summary>Also the golden's file name: <c>goldens/mark-hover.png</c>.</summary>
    public override string Name => "mark-hover";

    /// <summary>The table's own size, so the diff against <c>table.png</c> is the hover and nothing else.</summary>
    public override Vector2 WindowSize => new(1040f, 660f);

    public override Look Look { get; } = MountLook.Dense(Look.Eorzea());

    /// <summary>
    /// Onto the mark on frame 2 - the first frame the window can be hovered at all - and held: the last input is
    /// what makes the run long enough for the tooltip to be open on the captured frame.
    /// </summary>
    public override ReadOnlySpan<PreviewInput> Script => Hover;

    /// <summary>
    /// The pointer's moves: onto the mark from frame 2, then re-stated on every frame to the end.
    /// </summary>
    /// <remarks>
    /// The hover has to be continuous, not a flicker. A tooltip opens only after the item has been hovered for
    /// ImGui's short hover delay (0.4 s, 24 frames at the preview's sixtieth of a second), and the time is
    /// counted in frames the item was hovered - so a script that states the position once and then goes quiet
    /// leaves the tooltip closed. The sort-click scenes get away with a single move because a click only needs
    /// two adjacent frames. The pointer also stays on the mark at the end: parking it away, as those scenes do,
    /// would close the very tooltip this scene exists to draw.
    /// </remarks>
    private static readonly PreviewInput[] Hover = BuildScript();

    /// <summary>
    /// Move onto the mark on every frame from 2 to frame 120, where the run stops and the frame is captured.
    /// </summary>
    /// <remarks>
    /// 120, not 52: the tooltip fades in and the picture is not the settled one until it has. Rendering this
    /// scene at 120 frames and at 200 frames gives byte-identical images, so the captured frame is a rest state
    /// and not a frame of an animation - which is the same rule the sort-click pair's idle frames exist for.
    /// </remarks>
    /// <returns>The script, one move per frame.</returns>
    private static PreviewInput[] BuildScript()
    {
        const int lastFrame = 120;
        var script = new PreviewInput[lastFrame - 1];

        for (var frame = 2; frame <= lastFrame; frame++)
        {
            script[frame - 2] = new PreviewInput(frame, PreviewInputKind.Move, AstropeMark);
        }

        return script;
    }

    protected override void DrawScene() => view.Draw(state);
}
