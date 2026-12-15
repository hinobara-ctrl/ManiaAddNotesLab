using ManiaAddNotesLab.Core;

public sealed class PrefixTests
{
    private static P3CEventObservationRow Row(int end, int tapX, P3CQueryMode mode)
    {
        var chart = OsuBeatmap.Parse($"""
            [General]
            Mode:3
            [Difficulty]
            CircleSize:4
            [TimingPoints]
            0,500
            [HitObjects]
            64,192,0,128,0,200:0:0:0:0:
            192,192,0,1,0
            64,192,500,128,0,{end}:0:0:0:0:
            {tapX},192,500,1,0
            """);
        return P3CObservation.Observe(chart, mode).AnchoredEvents.Single(r => r.TimeMs == 500);
    }

    [Fact]
    public void MovingFutureReleaseOrChangingHeldOutAnswerPreservesQueryAndEvidence()
    {
        foreach (var mode in Enum.GetValues<P3CQueryMode>())
        {
            var original = Row(750, 192, mode);
            // Inclusive occupancy also admits the empty response at the first release.
            bool pooled = mode == P3CQueryMode.InclusiveOccupancyControl;
            Assert.Equal(!pooled, original.UniquePredictionMatchesTarget);
            foreach (var modified in new[] { Row(2100, 192, mode), Row(750, 448, mode) })
            {
                Assert.NotEqual(original.ChartFingerprint, modified.ChartFingerprint);
                Assert.Equal(original.QuerySignature, modified.QuerySignature);
                Assert.Equal(pooled ? 2 : 1, modified.ComparableDonorCount);
                Assert.Equal(P3CObservation.SerializeJson(original.Alternatives),
                    P3CObservation.SerializeJson(modified.Alternatives));
            }
            Assert.Equal(!pooled, Row(750, 448, mode).UniquePredictionWrongForTarget);
        }
    }
}
