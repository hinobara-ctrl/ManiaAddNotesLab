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

    [Fact]
    public void HistoricalEndpointCouplingChangesDonorsWhileMovingFutureReleasesDoesNot()
    {
        static P3CEventObservationRow AtThreeSeconds(int pastRelease, int currentRelease, int incomingRelease)
        {
            var chart = OsuBeatmap.Parse($"""
                [General]
                Mode:3
                [Difficulty]
                CircleSize:4
                [TimingPoints]
                0,500
                [HitObjects]
                192,192,500,128,0,{pastRelease}:0:0:0:0:
                64,192,1000,128,0,1500:0:0:0:0:
                320,192,1000,1,0
                192,192,2000,128,0,{currentRelease}:0:0:0:0:
                64,192,3000,128,0,{incomingRelease}:0:0:0:0:
                320,192,3000,1,0
                """);
            return P3CObservation.Observe(chart).AnchoredEvents.Single(r => r.TimeMs == 3000);
        }

        // Moving a future release can change the chart clock after the query.
        var gap = AtThreeSeconds(1800, 4500, 3500);
        var future = AtThreeSeconds(1800, 5200, 5400);
        var rearticulation = AtThreeSeconds(2000, 4500, 3500);
        Assert.Equal(gap.QuerySignature, future.QuerySignature);
        Assert.Equal(gap.QuerySignature, rearticulation.QuerySignature);
        Assert.Equal<int>(gap.GeometricallyLegalTapLanes, rearticulation.GeometricallyLegalTapLanes);
        Assert.Equal(1, gap.ComparableDonorCount);
        Assert.Equal(gap.ComparableDonorCount, future.ComparableDonorCount);
        Assert.Equal(P3CObservation.SerializeJson(gap.Alternatives), P3CObservation.SerializeJson(future.Alternatives));
        Assert.Equal(0, rearticulation.ComparableDonorCount);
        Assert.Equal(1, rearticulation.RejectedSameSignatureByForbiddenIdentityOrEndpointCount);
    }
}
