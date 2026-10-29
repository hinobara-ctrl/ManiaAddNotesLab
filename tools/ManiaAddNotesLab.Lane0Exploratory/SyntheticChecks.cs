using System.Collections.Immutable;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

internal static class SyntheticChecks
{
    internal static int Run(string repository)
    {
        var passed = 0;
        Check("managed heap budget does not exceed sixteen GiB", () =>
            Assert(GC.GetGCMemoryInfo().TotalAvailableMemoryBytes <= 17_179_869_184));
        Check("frozen expectations and literal inventory", () =>
        {
            var plan = ExploratoryInputs.FromFrozenRepository(repository); // tracked JSON only
            Assert(plan.Locations.Length == 12 && plan.UniqueOriginalObjects == 50_836);
            Assert(plan.Locations.Select(x => x.Sha256).Distinct().Count() == 11);
            Assert(plan.Locations.Single(x => x.PhysicalId == "D1").HistoricalLocationCandidates
                .SequenceEqual(new[] { "LOCATION_07", "LOCATION_08" }));
            Assert(plan.Locations.Single(x => x.PhysicalId == "D2").RelativePath ==
                "ManiaAddNotesLab-64eca68cb6f6401a8fbd4034d5a921ea/orgT - DESTINY (Baio) [Insane].osu");
        });

        using (var fixture = new SyntheticFixture())
        {
            ExploratoryRun? observed = null;
            Check("twelve real synthetic reads, eleven inputs and unchanged evaluator invocation", () =>
            {
                var calls = 0;
                observed = ExploratoryInputs.Evaluate(fixture.Corpus, fixture.Plan, inputs =>
                {
                    calls++;
                    return Lane0CorrectiveSuccessorEvaluationRunner.EvaluateScience(inputs);
                });
                Assert(calls == 1 && observed.Admission.Evidence.Length == 12
                    && observed.Admission.Inputs.Length == 11);
                Assert(observed.Admission.Inputs.Select(x => x.ChartId)
                    .SequenceEqual(observed.Admission.Inputs.Select(x => x.ChartId).Order(StringComparer.Ordinal)));
                Assert(observed.Admission.Evidence.Count(x => x.Sha256 == fixture.Plan.DuplicateSha256) == 2);
                Assert(observed.Admission.Evidence.Where(x => x.Sha256 == fixture.Plan.DuplicateSha256)
                    .All(x => x.DuplicateRoleProvenance == "NOT_INDEPENDENTLY_ESTABLISHED"));
                Assert(observed.Science.SchemaVersion == Lane0CorrectiveSuccessorEvaluationRunner.SchemaVersion);
                Assert(observed.Science.Outcome == "INVALID" && observed.Science.IntegrityFailures
                    .Any(x => x.Contains("historical snapshot mismatch", StringComparison.Ordinal)));
                Assert(observed.Science.ResearchRngCalls == 0 && observed.Science.InputsUnchanged
                    && !observed.Science.BehaviorChanged);
            });
            Check("exploratory outputs, checksums and separate physical evidence", () =>
            {
                var output = Path.Combine(fixture.Root, "output");
                ExploratoryOutput.Write(output, fixture.Plan, observed!);
                using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "exploratory_result.json")));
                var result = document.RootElement;
                Assert(result.GetProperty("mode").GetString() == "EXPLORATORY_NON_OFFICIAL"
                    && !result.GetProperty("officialRecertification").GetBoolean()
                    && result.GetProperty("physicalFiles").GetArrayLength() == 12);
                var inventory = File.ReadAllLines(Path.Combine(output, "exploratory_checksums.sha256"));
                Assert(inventory.Length == 5);
                foreach (var row in inventory)
                    Assert(row[..64] == Convert.ToHexString(SHA256.HashData(
                        File.ReadAllBytes(Path.Combine(output, row[66..])))));
                Throws(() => ExploratoryOutput.Write(output, fixture.Plan, observed!), "fresh nonexistent");
            });
        }

        Reject("missing secondary duplicate blocks before science", fixture =>
            File.Delete(fixture.PathFor(8)), "");
        Reject("changed secondary duplicate blocks before science", fixture =>
            File.AppendAllText(fixture.PathFor(8), "changed"), "SHA-256 mismatch");
        Reject("unexpected bytes block before science", fixture =>
            File.WriteAllText(fixture.PathFor(0), "unexpected"), "SHA-256 mismatch");
        Reject("parsed keymode mismatch", fixture => fixture.Replace(0,
            fixture.Plan.Locations[0] with { KeyCount = 18 }), "metadata mismatch");
        Reject("parsed family mismatch", fixture => fixture.Replace(0,
            fixture.Plan.Locations[0] with { Family = "WRONG" }), "metadata mismatch");
        Reject("parsed object count mismatch", fixture =>
        {
            fixture.Replace(0, fixture.Plan.Locations[0] with { OriginalObjects = 4 });
            fixture.Plan = fixture.Plan with { UniqueOriginalObjects = 34 };
        }, "metadata mismatch");
        Reject("invalid beatmap with matching synthetic SHA", fixture =>
        {
            var bytes = Encoding.UTF8.GetBytes("not an osu mania chart");
            File.WriteAllBytes(fixture.PathFor(0), bytes);
            fixture.Replace(0, fixture.Plan.Locations[0] with
            { Sha256 = Convert.ToHexString(SHA256.HashData(bytes)) });
        }, "Only osu!mania");
        Reject("eleven slots rejected", fixture => fixture.Plan = fixture.Plan with
        { Locations = fixture.Plan.Locations.RemoveAt(8) }, "twelve physical");
        Reject("case collision rejected", fixture => fixture.Replace(1,
            fixture.Plan.Locations[1] with { RelativePath = fixture.Plan.Locations[0].RelativePath.ToUpperInvariant() }),
            "relative paths must be unique");
        Reject("parent traversal rejected", fixture => fixture.Replace(0,
            fixture.Plan.Locations[0] with { RelativePath = "../outside.osu" }), "bounded relative paths");
        Reject("rooted path rejected", fixture => fixture.Replace(0,
            fixture.Plan.Locations[0] with { RelativePath = "/outside.osu" }), "bounded relative paths");
        Reject("third duplicate rejected", fixture => fixture.Replace(11,
            fixture.Plan.Locations[11] with { Sha256 = fixture.Plan.DuplicateSha256 }), "duplicate multiplicity");
        Reject("duplicate expected metadata inconsistency rejected", fixture => fixture.Replace(8,
            fixture.Plan.Locations[8] with { Family = "WRONG" }), "unique metadata");
        Check("unlisted locked file is not discovered or read", () =>
        {
            using var fixture = new SyntheticFixture();
            using var locked = new FileStream(Path.Combine(fixture.Corpus, "not-in-plan.osu"),
                FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None);
            var admission = ExploratoryInputs.Admit(fixture.Corpus, fixture.Plan);
            Assert(admission.Inputs.Length == 11 && admission.Evidence.Length == 12);
        });
        Check("corpus/output nesting is rejected", () =>
        {
            using var fixture = new SyntheticFixture();
            Throws(() => ExploratoryOutput.ValidateDestination(fixture.Corpus,
                Path.Combine(fixture.Corpus, "output")), "disjoint");
            Throws(() => ExploratoryOutput.ValidateDestination(fixture.Corpus, fixture.Corpus), "disjoint");
            Throws(() => ExploratoryOutput.ValidateDestination(fixture.Corpus, fixture.Root), "disjoint");
        });
        Check("real-run CLI rejects synthetic corpus against frozen expectations", () =>
        {
            using var fixture = new SyntheticFixture();
            var output = Path.Combine(fixture.Root, "must-not-be-created");
            var exit = ExploratoryCli.MainCommand(["--run-exploratory", "--repository-root", repository,
                "--corpus-root", fixture.Corpus, "--output", output]);
            Assert(exit == 1 && !Directory.Exists(output));
        });
        Check("unsupported official mode cannot start any route", () =>
            Assert(ExploratoryCli.MainCommand(["--official-run"]) == 1));
        Console.WriteLine($"SYNTHETIC CHECKS: {passed} passed / 0 failed. No physical C11 accessed.");
        return 0;

        void Check(string name, Action action)
        {
            action();
            passed++;
            Console.WriteLine($"PASS {name}");
        }

        void Reject(string name, Action<SyntheticFixture> mutate, string reason) => Check(name, () =>
        {
            using var fixture = new SyntheticFixture();
            mutate(fixture);
            var calls = 0;
            Throws(() => ExploratoryInputs.Evaluate(fixture.Corpus, fixture.Plan, _ =>
            { calls++; throw new InvalidOperationException("Science must not start."); }), reason);
            Assert(calls == 0);
        });
    }

    private static void Assert(bool condition)
    {
        if (!condition) throw new InvalidOperationException("Synthetic assertion failed.");
    }

    private static void Throws(Action action, string message)
    {
        try { action(); }
        catch (Exception exception) when (exception is IOException or InvalidDataException)
        {
            Assert(exception.Message.Contains(message, StringComparison.Ordinal));
            return;
        }
        throw new InvalidOperationException("Expected synthetic rejection was not observed.");
    }

    private sealed class SyntheticFixture : IDisposable
    {
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), "mania-lane0-synthetic-" + Guid.NewGuid().ToString("N"));
        internal string Corpus => Path.Combine(Root, "corpus");
        internal ExploratoryPlan Plan { get; set; }

        internal SyntheticFixture()
        {
            var locations = ImmutableArray.CreateBuilder<ExploratoryLocation>();
            for (var i = 0; i < 12; i++)
            {
                var content = i < 8 ? i : i == 8 ? 7 : i - 1;
                var keys = new[] { 4, 7, 10 }[content % 3];
                var text = $"osu file format v14\n[General]\nMode:3\n[Metadata]\nArtist:Synthetic {content}\n" +
                    $"Title:Tiny\nCreator:SelfTest\n[Difficulty]\nCircleSize:{keys}\n[TimingPoints]\n" +
                    "0,500,4,2,0,100,1,0\n[HitObjects]\n64,192,0,1,0,0:0:0:0:\n" +
                    "192,192,500,128,0,1500:0:0:0:0:\n320,192,2000,1,0,0:0:0:0:\n";
                var bytes = Encoding.UTF8.GetBytes(text);
                var relative = ExploratoryInputs.Inventory[i].RelativePath;
                var path = Path.Combine(Corpus, relative.Replace('/', Path.DirectorySeparatorChar));
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllBytes(path, bytes);
                locations.Add(new($"SYNTHETIC_{i:D2}", relative, Convert.ToHexString(SHA256.HashData(bytes)),
                    $"SYNTHETIC {content} | TINY | SELFTEST", keys, 3, []));
            }
            Plan = new("SYNTHETIC_NOT_FROZEN_C11", locations[7].Sha256, 33, locations.ToImmutable());
        }

        internal string PathFor(int index) => Path.Combine(Corpus,
            Plan.Locations[index].RelativePath.Replace('/', Path.DirectorySeparatorChar));
        internal void Replace(int index, ExploratoryLocation location) =>
            Plan = Plan with { Locations = Plan.Locations.SetItem(index, location) };
        public void Dispose() => Directory.Delete(Root, true); // Only this fixture's newly created tree.
    }
}
