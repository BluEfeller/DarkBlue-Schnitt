using DarkBlue;

public static class AlignmentTests
{
    public static void Run()
    {
        Box proposed = new(12, 14, 20, 10);
        var move = Alignment.Snap(proposed, [new Box(33, 25, 16, 20), new Box(11, 80, 8, 8)], 3);
        Check(move.box == new Box(13, 15, 20, 10) && move.guideX == 33 && move.guideY == 25,
            "Move snaps independently to the nearest target edges");
        var center = Alignment.Snap(proposed, [new Box(14, 60, 16, 10)], 1);
        Check(center.box == proposed && center.guideX == 22 && center.guideY is null,
            "Move aligns centers and leaves the other axis unchanged");
        var free = Alignment.Snap(proposed, [], 5);
        Check(free.box == proposed && free.guideX is null && free.guideY is null, "Move without targets");

        Box initial = new(10, 20, 100, 50);
        var resize = Alignment.Resize(initial, 2, 158, 94, [new Box(160, 95, 20, 20)], 3, 0.2, 2);
        Check(resize.box == new Box(10, 20, 150, 75) && resize.guideX == 160 && resize.guideY == 95,
            "Resize holds the anchor and retains aspect ratio while snapping");
        var opposite = Alignment.Resize(initial, 0, 60, 45, [], 0, 0.5, 2);
        Check(opposite.box == new Box(60, 45, 50, 25), "Moving the top-left holds the bottom-right");
        var limited = Alignment.Resize(initial, 1, 400, -125, [new Box(211, 0, 30, 30)], 2, 0.2, 2);
        Check(limited.box == new Box(10, -30, 200, 100) && limited.guideX is null,
            "Resize rejects snap factors above the upper limit");
        var minimum = Alignment.Resize(initial, 3, 140, 0, [], 0, 0.25, 2);
        Check(minimum.box == new Box(85, 20, 25, 12.5), "Resize stops at minimum without flipping");
    }

    private static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }
}
