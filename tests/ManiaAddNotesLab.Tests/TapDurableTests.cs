using System.Text;
using static ManiaAddNotesLab.Tests.TapPilotFixture;

namespace ManiaAddNotesLab.Tests;

// A private directory per synthetic test. Never accepts caller-supplied paths.
public sealed class TapDurableTests : IDisposable
{
    private const string Fixture = """
        osu file format v14
        [General]
        Mode:3
        [Metadata]
        Version:Prueba á
        BeatmapID:123
        [Difficulty]
        CircleSize:4
        [TimingPoints]
        0,500,4,2,0,100,1,0
        [HitObjects]
        64,192,0,1,0,0:0:0:0:
        320,192,0,1,0,0:0:0:0:
        64,192,100,1,0,0:0:0:0:
        """;

    private static readonly UTF8Encoding Utf8 = new(false, true);
    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("tap-proof-");
    private string Stage => Path.Combine(root.FullName, "trial.part");
    private string Final => Path.Combine(root.FullName, "trial.osu");

    public void Dispose()
    {
        File.Delete(Stage);
        File.Delete(Final);
        root.Delete();
    }

    private Proof Commit(CancellationToken token = default, Action<FileStream>? fault = null,
        Action? beforeMove = null, string fixture = Fixture)
    {
        bool owned = false;
        byte[] expected = [];
        string ReadBack()
        {
            byte[] actual = File.ReadAllBytes(Stage);
            if (!expected.AsSpan().SequenceEqual(actual)) throw new InvalidDataException("Byte mismatch.");
            return Utf8.GetString(actual);
        }

        try
        {
            var proof = Verify(fixture, 100, 2, text =>
            {
                expected = Utf8.GetBytes(text);
                using (var stream = new FileStream(Stage, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    owned = true;
                    stream.Write(expected);
                    fault?.Invoke(stream);
                    stream.Flush(flushToDisk: true);
                }
                return ReadBack();
            }, token);

            beforeMove?.Invoke();
            token.ThrowIfCancellationRequested();
            ReadBack();
            token.ThrowIfCancellationRequested();
            File.Move(Stage, Final, overwrite: false);
            owned = false;
            return proof;
        }
        finally { if (owned) File.Delete(Stage); }
    }

    [Fact]
    public void PublishesExactBytesOnlyAfterProof()
    {
        var text = Fixture.ReplaceLineEndings().Replace("Prueba á", "Prueba á [ADD 100]")
            .Replace("BeatmapID:123", "BeatmapID:0") + Environment.NewLine +
            "320,192,100,1,0,0:0:0:0:" + Environment.NewLine;
        var expected = Utf8.GetBytes(text);
        var proof = Commit(beforeMove: () =>
        {
            Assert.False(File.Exists(Final));
            Assert.Equal(expected, File.ReadAllBytes(Stage));
        });
        Assert.Equal(3, proof.AddedIndex);
        Assert.Equal(new[] { 0, 1, 2 }, proof.OriginalToOutput);
        Assert.Equal(expected, File.ReadAllBytes(Final));
        Assert.False(File.Exists(Stage));
    }

    [Fact]
    public void ExistingStageAndCompetingDestinationSurvive()
    {
        byte[] sentinel = [3, 1, 4];
        File.WriteAllBytes(Stage, sentinel);
        Assert.Throws<IOException>(() => Commit());
        Assert.Equal(sentinel, File.ReadAllBytes(Stage));
        Assert.False(File.Exists(Final));
        File.Delete(Stage);
        Assert.Throws<IOException>(() => Commit(beforeMove: () => File.WriteAllBytes(Final, sentinel)));
        Assert.Throws<IOException>(() => Commit());
        Assert.Equal(sentinel, File.ReadAllBytes(Final));
        Assert.False(File.Exists(Stage));
    }

    [Fact]
    public void CancellationBeforeWriteDuringWriteAndAfterProof()
    {
        using var early = new CancellationTokenSource();
        early.Cancel();
        Assert.Throws<OperationCanceledException>(() => Commit(early.Token, _ => Assert.Fail("Unexpected write.")));
        using var during = new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(() => Commit(during.Token, _ => during.Cancel()));
        using var late = new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(() => Commit(late.Token, beforeMove: late.Cancel));
        Assert.Empty(root.GetFileSystemInfos());
    }

    [Fact]
    public void FailedPartialAndAlteredWritesLeaveNothing()
    {
        Assert.Throws<IOException>(() => Commit(fault: s =>
        {
            s.SetLength(8);
            throw new IOException("Simulated write failure.");
        }));
        Assert.Throws<InvalidDataException>(() => Commit(fault: s => s.SetLength(s.Length - 1)));
        Assert.Throws<InvalidDataException>(() => Commit(fault: s => { s.Position = 0; s.WriteByte(0); }));
        Assert.Throws<InvalidDataException>(() => Commit(beforeMove: () => File.AppendAllText(Stage, "x")));
        Assert.Empty(root.GetFileSystemInfos());
    }

    [Fact]
    public void ValidTransportCannotPublishFailedProof()
    {
        // A second header survives serialization but offsets the writer's lineage check.
        var duplicate = Fixture.Replace("[HitObjects]", "[HitObjects]\n[HitObjects]");
        bool wrote = false;
        Assert.Throws<InvalidDataException>(() => Commit(fixture: duplicate, fault: _ => wrote = true,
            beforeMove: () => Assert.Fail("Failed proof reached publication.")));
        Assert.True(wrote);
        Assert.Empty(root.GetFileSystemInfos());
    }
}
