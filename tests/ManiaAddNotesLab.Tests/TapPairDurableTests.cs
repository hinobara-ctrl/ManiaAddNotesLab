using System.Text;
using ManiaAddNotesLab.Core;
using static ManiaAddNotesLab.Tests.TapPilotFixture;

namespace ManiaAddNotesLab.Tests;

// Synthetic transport only. The owned directory is shared by staging and final paths.
public sealed class TapPairDurableTests : IDisposable
{
    private const string Fixture = """
        osu file format v14
        [General]
        Mode:3
        [Metadata]
        Version:fixture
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

    private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("tap-pair-");
    private static readonly UTF8Encoding Utf8 = new(false, true);
    private string Final => Path.Combine(root.FullName, "pair");

    private static void CheckExact(string path, byte[] expected)
    {
        if (!File.ReadAllBytes(path).AsSpan().SequenceEqual(expected))
            throw new InvalidDataException("Staged variant differs from proof.");
    }

    private static (Proof Proof, byte[] Bytes) Stage(string path, string fixture, int time, int lane,
        CancellationToken stop, Action<FileStream>? fault)
    {
        byte[] expected = [];
        var proof = Verify(fixture, time, lane, text =>
        {
            expected = Utf8.GetBytes(text);
            using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                output.Write(expected);
                fault?.Invoke(output);
                output.Flush(true);
            }
            CheckExact(path, expected);
            return Utf8.GetString(expected);
        }, stop);
        return (proof, expected);
    }

    private (Pair Draw, Proof Treatment, Proof Control) Commit(string fixture, int controlSeed,
        CancellationToken stop = default, Action<FileStream>? writeSecond = null, Action<string>? beforePublish = null)
    {
        stop.ThrowIfCancellationRequested();
        if (Path.Exists(Final)) throw new IOException("Destination already exists.");
        var draw = Draw(OsuBeatmap.Parse(fixture), 1, 41, 51, controlSeed);
        if (!draw.Admitted) throw new InvalidDataException("No eligible event.");

        string staging = Path.Combine(root.FullName, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(staging);
        string first = Path.Combine(staging, "A.osu");
        string second = Path.Combine(staging, "B.osu");
        try
        {
            var a = Stage(first, fixture, draw.Time!.Value, draw.U!.Value, stop, null);
            var b = Stage(second, fixture, draw.Time.Value, draw.C!.Value, stop, writeSecond);
            if (a.Proof.Source != b.Proof.Source || a.Proof.Time != b.Proof.Time
                || (draw.U == draw.C) != a.Bytes.AsSpan().SequenceEqual(b.Bytes))
                throw new InvalidDataException("Paired outputs disagree with assignment.");

            beforePublish?.Invoke(staging);
            CheckExact(first, a.Bytes);
            CheckExact(second, b.Bytes);
            stop.ThrowIfCancellationRequested();
            Directory.Move(staging, Final);
            return (draw, a.Proof, b.Proof);
        }
        finally
        {
            // Only the two files created by this fixture belong to the staging directory.
            if (Directory.Exists(staging))
            {
                File.Delete(first);
                File.Delete(second);
                Directory.Delete(staging);
            }
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PublishesPairAndRetainsForcedOrDrawnEquality(bool equal)
    {
        int seed = Enumerable.Range(0, 32).First(s =>
        {
            var draw = Draw(OsuBeatmap.Parse(Fixture), 1, 41, 51, s);
            return (draw.U == draw.C) == equal;
        });
        var original = Path.Combine(root.FullName, "original.osu");
        File.WriteAllText(original, Fixture, Utf8);
        var result = Commit(File.ReadAllText(original, Utf8), seed, beforePublish: stage =>
        {
            Assert.False(Directory.Exists(Final));
            Assert.Equal(2, Directory.GetFiles(stage).Length);
        });
        Assert.Equal(result.Treatment.Time, result.Control.Time);
        Assert.Equal(equal, result.Treatment.Lane == result.Control.Lane);
        Assert.Equal(equal, File.ReadAllBytes(Path.Combine(Final, "A.osu")).AsSpan()
            .SequenceEqual(File.ReadAllBytes(Path.Combine(Final, "B.osu"))));
        Assert.Equal(Fixture, File.ReadAllText(original, Utf8));
        File.Delete(original);
    }

    [Fact]
    public void FailedSecondWriteRollsBackTheFirst()
    {
        Assert.Throws<IOException>(() => Commit(Fixture, 1, writeSecond: stream =>
        {
            stream.SetLength(1);
            throw new IOException("Simulated transport failure.");
        }));
        Assert.Empty(root.GetFileSystemInfos());
    }

    [Fact]
    public void LateCancellationAndCorruptClosedFilePreventVisibility()
    {
        using var stop = new CancellationTokenSource();
        Assert.Throws<OperationCanceledException>(() => Commit(Fixture, 1, stop.Token, beforePublish: _ => stop.Cancel()));
        Assert.Throws<InvalidDataException>(() => Commit(Fixture, 1,
            beforePublish: stage => File.AppendAllText(Path.Combine(stage, "B.osu"), "x")));
        Assert.Empty(root.GetFileSystemInfos());
    }

    [Fact]
    public void CompetingFinalDirectorySurvives()
    {
        Assert.ThrowsAny<IOException>(() => Commit(Fixture, 1, beforePublish: _ =>
        {
            Directory.CreateDirectory(Final);
            File.WriteAllText(Path.Combine(Final, "sentinel"), "original");
        }));
        Assert.Equal("original", File.ReadAllText(Path.Combine(Final, "sentinel")));
        Assert.Single(root.GetDirectories());
        File.Delete(Path.Combine(Final, "sentinel"));
    }

    public void Dispose()
    {
        if (Directory.Exists(Final))
        {
            File.Delete(Path.Combine(Final, "A.osu"));
            File.Delete(Path.Combine(Final, "B.osu"));
            Directory.Delete(Final);
        }
        File.Delete(Path.Combine(root.FullName, "original.osu"));
        root.Delete();
    }
}
