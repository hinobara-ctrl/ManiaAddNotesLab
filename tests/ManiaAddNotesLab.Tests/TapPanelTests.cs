using System.Security.Cryptography;
using System.Text;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.Tests;

public sealed class TapPanelTests
{
    private const string Fixture = """
        [General]
        Mode:3
        [Difficulty]
        CircleSize:4
        [TimingPoints]
        0,500
        [HitObjects]
        64,192,-100,1,0
        320,192,-100,1,0
        64,192,0,1,0
        64,192,100,1,0
        448,192,100,1,0
        64,192,200,1,0
        """;

    private static TapPanelInput.Expected Pin(byte[] bytes) =>
        new(Convert.ToHexString(SHA256.HashData(bytes)), bytes.Length, 4, 6, 4);

    [Fact]
    public void VerifiedBytesRangeEarlierWitnessesCompetitionAndDenominators()
    {
        var bytes = Encoding.UTF8.GetBytes(Fixture);
        var report = TapObservation.Measure(bytes, Pin(bytes), new(0, 200));
        Assert.True(report.IsValidObservationalRun);
        Assert.Equal(4, report.WholeChartShadowQueries);
        Assert.Equal(3, report.ExecutedQueries);
        Assert.Equal(1, report.OutOfRangeEventCount);
        Assert.Equal(2, report.EventsWithAlternatives);
        Assert.Equal(1, report.SingleAlternativeEvents);
        Assert.Equal(1, report.CompetingAlternativeEvents);
        Assert.Equal(3, report.TotalWitnessReferences);
        Assert.Equal(2, report.PreRangeWitnessReferenceCount);
        Assert.Equal(8, report.TotalGeometricallyLegalCandidates);
        Assert.Equal(3, report.TotalEvidenceLegalIntersectionCandidates);
        Assert.Equal(1, report.UEligibleEvents);
        Assert.Equal(1, report.ControlCAvailableEvents);
        Assert.Equal(1, report.UAndCCanDifferEvents);
        Assert.Equal(2, report.Abstentions.TotalAbstentions);
        Assert.Equal(2, report.Rows[0].StrictLaneU);
        Assert.Null(report.Rows[2].StrictLaneU);
        Assert.Equal(report.Rows.Sum(r => r.TotalWitnessReferences), report.TotalWitnessReferences);
        var panel = TapObservation.Aggregate("synthetic", [report]);
        Assert.Equal(report.Denominators, panel.Denominators);
        Assert.Equal(TapObservation.SerializeJson(report),
            TapObservation.SerializeJson(TapObservation.Measure(bytes, Pin(bytes), new(0, 200))));
        Assert.Throws<InvalidDataException>(() => TapObservation.Aggregate("invalid", [report, report]));
    }

    [Fact]
    public void IntegrityStopsAreDifferentFromExclusionsAndNegativeResults()
    {
        var bytes = Encoding.UTF8.GetBytes(Fixture);
        var pin = Pin(bytes);
        foreach (var bad in new[] { pin with { Keys = 7 }, pin with { Bytes = bytes.Length - 1 },
            pin with { Events = 3 }, pin with { Objects = 5 }, pin with { Sha256 = new string('0', 64) } })
            Assert.Throws<InvalidDataException>(() => TapObservation.Measure(bytes, bad, new()));
        foreach (var malformed in new[] { bytes.Append((byte)255).ToArray(), bytes.Append((byte)0).ToArray(),
            Encoding.UTF8.GetBytes(Fixture + "\n[HitObjects]"),
            Encoding.UTF8.GetBytes(Fixture.Replace("320,192", "-1,192")) })
            Assert.Throws<InvalidDataException>(() => TapObservation.Measure(malformed, Pin(malformed), new()));
        Assert.Throws<OperationCanceledException>(() =>
            TapObservation.Measure(bytes, pin, new(), new CancellationToken(true)));
        Assert.Throws<ArgumentException>(() => TapObservation.Measure(bytes, pin, new(200, 1)));
        var ln = Encoding.UTF8.GetBytes(Fixture.Replace("320,192,-100,1,0", "320,192,-100,128,0,10:0:0:0:"));
        var excluded = TapObservation.Measure(ln, Pin(ln), new());
        Assert.Equal(TapChartStatus.ExcludedOutOfScope, excluded.Status);
        Assert.Equal(0, excluded.ExecutedQueries);
        var none = TapObservation.Measure(bytes, pin, new(201, null));
        Assert.Equal(TapChartObservationalOutcome.NoInRangeEvents, none.Outcome);
        Assert.Equal(0, none.UEligibleEvents);
    }

    [Fact]
    public void BadCallbackCannotPromoteCompetitionOrSilentlySuppressU()
    {
        var chart = OsuBeatmap.Parse(Fixture);
        foreach (var time in new[] {0, 200})
        {
            var report = TapObservation.Observe(chart, new(time, time), _ =>
                (new[] { 1, 2 }, time == 200 ? 2 : null));
            Assert.Equal(TapChartStatus.IntegrityFailure, report.Status);
            Assert.Equal(0, report.UEligibleEvents);
            Assert.Equal(0, report.Abstentions.TotalAbstentions);
        }
    }
}
