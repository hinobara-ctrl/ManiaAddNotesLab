using System.Globalization;
using ManiaAddNotesLab.Core;

namespace ManiaAddNotesLab.Tests;

// Adapted from the independent Claude Code prefix and identity audit.
public sealed class TapPrefixTests
{
    private static ManiaChart Chart(int k, params (int Time, int Lane)[] heads) => new()
    {
        KeyCount = k, Lines = [], TimingPoints = [new TimingPoint(0, 500)],
        OriginalObjects = heads.Select((h, i) => ManiaObject.Tap(h.Lane, h.Time, sequence: i)).ToArray()
    };

    private static string ShadowExact(ManiaChart chart) => string.Join('\n', TapHeadShadow.Inspect(chart).Select(r =>
        $"t={r.Time}|E={Ids(r.EventIds.Select(x => x.Value))}|" + string.Join(';',
            r.Alternatives.OrderBy(a => a.Key.CompletionLane).Select(a => $"{a.Key.CompletionLane}:[" +
                string.Join(',', a.Witnesses.Select(w =>
                    $"{w.HeadTime}/{Ids(w.FullOriginalMemberObservationIds.Select(x => x.Value))}/" +
                    $"{Ids(w.VisibleReducedMemberObservationIds.Select(x => x.Value))}/{w.CompletionObservationId.Value}"))
                + "]"))));

    // Semantic form: identities replaced by (time, lane) so array permutations and appended content compare.
    private static string ShadowSemantic(ManiaChart chart, int? upToTime = null)
    {
        string L(IEnumerable<OriginalObservationId> ids) =>
            string.Join(',', ids.Select(x => chart.OriginalObjects[x.Value].Lane).Order());
        return string.Join('\n', TapHeadShadow.Inspect(chart).Where(r => upToTime is null || r.Time <= upToTime)
            .Select(r => $"t={r.Time}|Q={L(r.EventIds)}|" + string.Join(';',
                r.Alternatives.OrderBy(a => a.Key.CompletionLane).Select(a => $"{a.Key.CompletionLane}:[" +
                    string.Join(',', a.Witnesses.Select(w => $"{w.HeadTime}/{L(w.FullOriginalMemberObservationIds)}/" +
                        $"{L(w.VisibleReducedMemberObservationIds)}/" +
                        $"{chart.OriginalObjects[w.CompletionObservationId.Value].Lane}")) + "]"))));
    }

    private static string Ids(IEnumerable<int> ids) => string.Join(',', ids);

    private static List<(int Time, int Lane)> RandomHeads(Random rng, int k, int events, int maxChord, int timeStep)
    {
        var heads = new List<(int, int)>();
        var t = rng.Next(-2000, 2000);
        for (var e = 0; e < events; e++)
        {
            t += 1 + rng.Next(timeStep);
            var size = 1 + rng.Next(Math.Min(k, maxChord));
            foreach (var lane in Enumerable.Range(0, k).OrderBy(_ => rng.Next()).Take(size)) heads.Add((t, lane));
        }
        return heads;
    }

    [Fact]
    public void PrefixInvariance_AppendingAdmissibleFutureEvents()
    {
        var rng = new Random(99);
        var fingerprintChanges = 0;
        for (var trial = 0; trial < 200; trial++)
        {
            var k = 2 + rng.Next(7);
            var prefix = RandomHeads(rng, k, 1 + rng.Next(20), 3, 50);
            var cut = prefix.Max(h => h.Time);
            var raw = RandomHeads(rng, k, 1 + rng.Next(20), 3, 50);
            var shift = cut + 1 - raw.Min(h => h.Time);
            var future = raw.Select(h => (Time: h.Time + shift, h.Lane)).ToList();
            // future reuses prefix states, so it would create new donors for later queries only
            future.AddRange(prefix.Select(h => (Time: h.Time + shift + 100_000, h.Lane)));
            var a = Chart(k, prefix.ToArray());
            // appended at the end: identities of prefix objects are unchanged, exact compare is legitimate
            var appended = Chart(k, prefix.Concat(future).ToArray());
            var exactA = ShadowExact(a);
            var exactB = string.Join('\n', ShadowExact(appended).Split('\n').Take(exactA.Split('\n').Length));
            Assert.Equal(exactA, exactB);
            // inserted at the front of the array: identities shift, compare semantically
            var front = Chart(k, future.Concat(prefix).ToArray());
            Assert.Equal(ShadowSemantic(a), ShadowSemantic(front, cut));
            if (TapHeadShadow.Inspect(a)[0].Fingerprint != TapHeadShadow.Inspect(appended)[0].Fingerprint) fingerprintChanges++;
        }
        Assert.Equal(200, fingerprintChanges); // the global label changes, decisions do not
    }

    [Fact]
    public void PrefixInvariance_FutureDonorOfSameStateDoesNotLeakBackwards()
    {
        var a = Chart(4, (0, 0), (10, 0), (10, 2), (20, 0));
        var b = Chart(4, (0, 0), (10, 0), (10, 2), (20, 0), (30, 0), (30, 1), (30, 3), (40, 0), (40, 3));
        Assert.Equal(ShadowSemantic(a), ShadowSemantic(b, 20));
        Assert.Empty(TapHeadShadow.Inspect(b)[0].Alternatives);
    }

    [Fact]
    public void DomainChangingFutureEdit_IsRejectedNotSilentlyDifferent()
    {
        // No invariance is required when the future edit takes the chart out of the authorised domain.
        var prefix = Chart(4, (0, 0), (0, 2), (10, 0)).OriginalObjects;
        foreach (var bad in new[] { ManiaObject.Ln(1, 50, 90), ManiaObject.Tap(1, 50, synthetic: true),
                     ManiaObject.Tap(0, 10), ManiaObject.Tap(4, 50) })
            Assert.ThrowsAny<ArgumentException>(() => TapHeadShadow.Inspect(new ManiaChart
            {
                KeyCount = 4, Lines = [], TimingPoints = [new TimingPoint(0, 500)],
                OriginalObjects = [.. prefix, bad]
            }));
    }

    private static CultureInfo OddMinus()
    {
        var c = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        c.NumberFormat.NegativeSign = "~";
        return c;
    }

    private static T Under<T>(CultureInfo culture, Func<T> f)
    {
        var (old, oldUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try { CultureInfo.CurrentCulture = culture; CultureInfo.CurrentUICulture = culture; return f(); }
        finally { CultureInfo.CurrentCulture = old; CultureInfo.CurrentUICulture = oldUi; }
    }

    private static readonly ManiaChart NegativeTimeChart = Chart(4, (-300, 0), (-300, 2), (-100, 0), (50, 1), (50, 3), (90, 1));

    [Fact]
    public void Contract_FingerprintIsCultureInvariant()
    {
        // Spec §2.1: fingerprint labels provenance. ComputeFingerprint appends int fields with StringBuilder.Append(int),
        // which formats with CurrentCulture (negative times / sequences).
        var a = Under(CultureInfo.InvariantCulture, () => TapHeadShadow.Inspect(NegativeTimeChart)[0].Fingerprint);
        var b = Under(OddMinus(), () => TapHeadShadow.Inspect(NegativeTimeChart)[0].Fingerprint);
        Assert.Equal(a, b);
    }

    [Fact]
    public void Contract_WitnessSourceGroupIdIsCultureInvariantModuloFingerprint()
    {
        // SourceGroupId = "{fp}/H-{HeadTime}-..." built with an interpolated int (CurrentCulture).
        string Ids() => string.Join('|', TapHeadShadow.Inspect(NegativeTimeChart).SelectMany(r => r.Alternatives)
            .SelectMany(a => a.Witnesses).Select(w => w.SourceGroupId[(w.SourceGroupId.IndexOf('/') + 1)..]));
        var a = Under(CultureInfo.InvariantCulture, Ids);
        var b = Under(OddMinus(), Ids);
        Assert.Equal(a, b);
    }
}
