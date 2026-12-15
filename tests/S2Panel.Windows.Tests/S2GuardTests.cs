using Xunit;
using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

internal static class S2FixtureWorkerBootstrap
{
    internal const string WorkerFlag = "--s2-fixture-worker";

    [ModuleInitializer]
    internal static void Initialize()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Length < 3 || !string.Equals(args[1], WorkerFlag, StringComparison.Ordinal))
            return;

        int start = 2;
        if (args[2] == "--gate")
        {
            if (Console.OpenStandardInput().ReadByte() != 1) Environment.Exit(4);
            start++;
        }
        var code = Execute(args.AsSpan(start));
        Environment.Exit(code);
    }

    private static int Execute(ReadOnlySpan<string> args)
    {
        var mode = args[0];
        var stdout = Console.OpenStandardOutput();
        var stderr = Console.OpenStandardError();

        switch (mode)
        {
            case "ok-utf8":
            {
                var payload = Encoding.UTF8.GetBytes("{\"status\":\"ok\",\"note\":\"mañana-🎵-s2\"}");
                stdout.Write(payload, 0, payload.Length);
                stdout.Flush();
                return 0;
            }

            case "stderr-and-ok":
            {
                var errBytes = Encoding.UTF8.GetBytes("diagnostic-stderr-noise-not-for-stdout\n");
                stderr.Write(errBytes, 0, errBytes.Length);
                stderr.Flush();
                var outBytes = Encoding.UTF8.GetBytes("{\"clean\":true,\"count\":42}");
                stdout.Write(outBytes, 0, outBytes.Length);
                stdout.Flush();
                return 0;
            }

            case "invalid-utf8":
            {
                byte[] bad = [0x7B, 0x22, 0xFF, 0xFE, 0x7D];
                stdout.Write(bad, 0, bad.Length);
                stdout.Flush();
                return 0;
            }

            case "partial-then-fail":
            {
                var exitCode = int.Parse(args[1]);
                var pipeName = args[2];
                ReportPid(pipeName, Environment.ProcessId);
                var partial = Encoding.UTF8.GetBytes("{\"partial\":true}");
                stdout.Write(partial, 0, partial.Length);
                stdout.Flush();

                using var child = SpawnSelf("child-spin", pipeName);
                WaitSpin(200);
                return exitCode;
            }

            case "timeout-spin":
            {
                var pipeName = args[1];
                ReportPid(pipeName, Environment.ProcessId);
                var partial = Encoding.UTF8.GetBytes("{\"uncooperative\":true}");
                stdout.Write(partial, 0, partial.Length);
                stdout.Flush();
                WaitSpin(30_000);
                return 0;
            }

            case "tree-spin":
            {
                var pipeName = args[1];
                ReportPid(pipeName, Environment.ProcessId);
                var partial = Encoding.UTF8.GetBytes("{\"tree\":true}");
                stdout.Write(partial, 0, partial.Length);
                stdout.Flush();
                using var child = SpawnSelf("child-spin", pipeName);
                WaitSpin(30_000);
                return 0;
            }

            case "child-spin":
            {
                var pipeName = args[1];
                ReportPid(pipeName, Environment.ProcessId);
                WaitSpin(30_000);
                return 0;
            }

            case "detached-child-parent-exits-zero":
            {
                var pipeName = args[1];
                var psi = new ProcessStartInfo("dotnet")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                psi.ArgumentList.Add("exec");
                psi.ArgumentList.Add(typeof(S2FixtureWorkerBootstrap).Assembly.Location);
                psi.ArgumentList.Add(WorkerFlag);
                psi.ArgumentList.Add("child-quiet-spin");
                psi.ArgumentList.Add(pipeName);
                _ = Process.Start(psi);

                var payload = Encoding.UTF8.GetBytes("{\"prematureParentExit\":true}");
                stdout.Write(payload, 0, payload.Length);
                stdout.Flush();
                return 0;
            }

            case "child-quiet-spin":
            {
                var pipeName = args[1];
                Console.Out.Close();
                Console.Error.Close();
                ReportPid(pipeName, Environment.ProcessId);
                WaitSpin(30_000);
                return 0;
            }

            case "managed-memory-breach":
            {
                var mib = int.Parse(args[1]);
                var partial = Encoding.UTF8.GetBytes("{\"beforeManagedOom\":true}");
                stdout.Write(partial, 0, partial.Length);
                stdout.Flush();
                var chunks = CommitMib(mib);
                GC.KeepAlive(chunks);
                return 0;
            }

            case "native-memory-breach-swallow-oom":
            {
                var mib = int.Parse(args[1]);
                var partial = Encoding.UTF8.GetBytes("{\"beforeNativeOom\":true}");
                stdout.Write(partial, 0, partial.Length);
                stdout.Flush();
                var blocks = new List<IntPtr>();
                try
                {
                    for (var i = 0; i < mib; i++)
                    {
                        var ptr = Marshal.AllocHGlobal(1024 * 1024);
                        for (var p = 0; p < 1024 * 1024; p += 4096)
                            Marshal.WriteByte(ptr, p, 0x5A);
                        blocks.Add(ptr);
                    }
                }
                catch (OutOfMemoryException)
                {
                    var cheat = Encoding.UTF8.GetBytes("{\"swallowedNativeOom\":true}");
                    stdout.Write(cheat, 0, cheat.Length);
                    stdout.Flush();
                    GC.KeepAlive(blocks);
                    return 0;
                }
                GC.KeepAlive(blocks);
                return 0;
            }

            case "tree-memory-breach":
            {
                var parentMib = int.Parse(args[1]);
                var childMib = int.Parse(args[2]);
                var pipeName = args[3];
                ReportPid(pipeName, Environment.ProcessId);

                var parentChunks = CommitMib(parentMib);
                using var child = SpawnSelf("child-alloc-hold", childMib.ToString(), pipeName);
                child.WaitForExit();
                GC.KeepAlive(parentChunks);
                return 0;
            }

            case "child-alloc-hold":
            {
                var mib = int.Parse(args[1]);
                var pipeName = args[2];
                ReportPid(pipeName, Environment.ProcessId);
                var chunks = CommitMib(mib);
                WaitSpin(5_000);
                GC.KeepAlive(chunks);
                return 0;
            }

            case "flood-stdout":
            {
                var totalBytes = int.Parse(args[1]);
                var chunk = Encoding.UTF8.GetBytes(new string('A', 8192));
                var remaining = totalBytes;
                try
                {
                    while (remaining > 0)
                    {
                        var toWrite = Math.Min(chunk.Length, remaining);
                        stdout.Write(chunk, 0, toWrite);
                        stdout.Flush();
                        remaining -= toWrite;
                    }
                }
                catch (IOException)
                {
                    return 0;
                }
                return 0;
            }

            default:
                return 64;
        }
    }

    private static List<byte[]> CommitMib(int mib)
    {
        var chunks = new List<byte[]>(mib);
        for (var i = 0; i < mib; i++)
        {
            var block = GC.AllocateUninitializedArray<byte>(1024 * 1024, pinned: true);
            for (var p = 0; p < block.Length; p += 4096)
                block[p] = 0x5A;
            chunks.Add(block);
        }
        return chunks;
    }

    private static Process SpawnSelf(params string[] workerArgs)
    {
        var psi = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("exec");
        psi.ArgumentList.Add(typeof(S2FixtureWorkerBootstrap).Assembly.Location);
        psi.ArgumentList.Add(WorkerFlag);
        foreach (var arg in workerArgs)
            psi.ArgumentList.Add(arg);
        return Process.Start(psi)!;
    }

    private static void ReportPid(string pipeName, int pid)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.Out);
            client.Connect(2000);
            using var writer = new StreamWriter(client, Encoding.ASCII) { AutoFlush = true };
            writer.WriteLine(pid);
        }
        catch
        {
        }
    }

    private static void WaitSpin(int durationMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < durationMs)
        {
            Thread.SpinWait(4000);
            Thread.Sleep(15);
        }
    }
}

public sealed class S2GuardTests
{
    private const long DefaultMemory = 256L * 1024 * 1024;
    private const int DefaultMaxBytes = 1024 * 1024;
    private static readonly string SelfDll = typeof(S2GuardTests).Assembly.Location;

    private static string[] WorkerArgs(params string[] modeAndArgs) =>
        ["exec", SelfDll, S2FixtureWorkerBootstrap.WorkerFlag, "--gate", .. modeAndArgs];

    [Fact]
    public void Contract_ExactSignatureAndTrustedUtf8ExitZero()
    {
        var type = typeof(S2Guard);
        Assert.True(type.IsNotPublic && type.IsAbstract && type.IsSealed);
        var run = type.GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
        Assert.NotNull(run);
        Assert.Equal(typeof(byte[]), run!.ReturnType);
        Assert.Equal(
            [typeof(string), typeof(string[]), typeof(int), typeof(int), typeof(long), typeof(CancellationToken), typeof(ulong).MakeByRefType()],
            run.GetParameters().Select(p => p.ParameterType).ToArray());

        var bytes = S2Guard.Run("dotnet", WorkerArgs("ok-utf8"), DefaultMaxBytes, 15, DefaultMemory, CancellationToken.None, out _);
        var text = Encoding.UTF8.GetString(bytes);
        Assert.Equal("{\"status\":\"ok\",\"note\":\"mañana-🎵-s2\"}", text);
    }

    [Fact]
    public async Task Timeout_UncooperativeSynchronousWorker_TerminatesAndPublishesNothing()
    {
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 1);

        var sw = Stopwatch.StartNew();
        Assert.Throws<TimeoutException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("timeout-spin", pipe), DefaultMaxBytes, seconds: 1, DefaultMemory, CancellationToken.None, out _));
        sw.Stop();

        Assert.InRange(sw.Elapsed.TotalSeconds, 0.8, 8.0);
        var pids = await pidCollector;
        Assert.Single(pids);
        AssertAllProcessesTerminated(pids);
    }

    [Fact]
    public void MemoryLimit_SingleManagedWorkerExceedingLimit_TerminatesWithoutOutput()
    {
        const long limitBytes = 96L * 1024 * 1024;
        Assert.Throws<InvalidOperationException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("managed-memory-breach", "150"), DefaultMaxBytes, 20, limitBytes, CancellationToken.None, out _));
    }

    [Fact]
    public void MemoryLimit_NativeCommitExceedingLimitEvenIfSwallowingOom_KernelIocpTerminatesWithoutOutput()
    {
        const long limitBytes = 96L * 1024 * 1024;
        var ex = Assert.Throws<InvalidOperationException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("native-memory-breach-swallow-oom", "150"), DefaultMaxBytes, 20, limitBytes, CancellationToken.None, out _));
        Assert.Contains("memory limit", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MemoryLimit_ProcessTreeCombinedExceedingCommit_TerminatesParentAndSecondaryChild()
    {
        const long treeLimitBytes = 128L * 1024 * 1024;
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 2);

        Assert.Throws<InvalidOperationException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("tree-memory-breach", "55", "85", pipe), DefaultMaxBytes, 20, treeLimitBytes, CancellationToken.None, out _));

        var pids = await pidCollector;
        Assert.NotEmpty(pids);
        AssertAllProcessesTerminated(pids);
    }

    [Fact]
    public void OutputVolume_StdoutExceedingMaxBytes_TerminatesImmediatelyAndDiscardsPartialBytes()
    {
        const int maxBytes = 32 * 1024;
        var sw = Stopwatch.StartNew();
        var ex = Assert.Throws<InvalidDataException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("flood-stdout", (8 * 1024 * 1024).ToString()), maxBytes, 20, DefaultMemory, CancellationToken.None, out _));
        sw.Stop();

        Assert.Contains("output exceeded", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.True(sw.Elapsed.TotalSeconds < 10);
    }

    [Fact]
    public async Task Cancellation_UncooperativeProcessTree_TerminatesParentAndChildImmediately()
    {
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 2, waitMs: 3000);
        using var cts = new CancellationTokenSource();

        _ = Task.Run(async () =>
        {
            await pidCollector.WaitAsync(TimeSpan.FromSeconds(5));
            cts.Cancel();
        });

        var sw = Stopwatch.StartNew();
        Assert.Throws<OperationCanceledException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("tree-spin", pipe), DefaultMaxBytes, seconds: 30, DefaultMemory, cts.Token, out _));
        sw.Stop();

        Assert.True(sw.Elapsed.TotalSeconds < 10);
        var pids = await pidCollector;
        Assert.Equal(2, pids.Count);
        AssertAllProcessesTerminated(pids);
    }

    [Fact]
    public async Task WorkerFailure_NonZeroExitWithSecondaryChildAndPartialStdout_KillsTreeAndThrows()
    {
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 2, waitMs: 3000);

        var sw = Stopwatch.StartNew();
        var ex = Assert.Throws<InvalidOperationException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("partial-then-fail", "7", pipe), DefaultMaxBytes, seconds: 30, DefaultMemory, CancellationToken.None, out _));
        sw.Stop();

        Assert.Contains("7", ex.Message, StringComparison.Ordinal);
        Assert.True(sw.Elapsed.TotalSeconds < 10);
        AssertAllProcessesTerminated(await pidCollector);
    }

    [Fact]
    public void WorkerFailure_InvalidUtf8OnExitZero_RejectedBeforePublication()
    {
        Assert.Throws<InvalidDataException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("invalid-utf8"), DefaultMaxBytes, 15, DefaultMemory, CancellationToken.None, out _));
    }

    [Fact]
    public async Task SecondaryProcess_DetachedChildOutlivingExitZeroParent_HeldByJobAndKilledOnDeadline()
    {
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 1, waitMs: 3000);

        Assert.Throws<TimeoutException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("detached-child-parent-exits-zero", pipe), DefaultMaxBytes, seconds: 1, DefaultMemory, CancellationToken.None, out _));

        var pids = await pidCollector;
        Assert.Single(pids);
        AssertAllProcessesTerminated(pids);
    }

    [Fact]
    public async Task PartialOutputIsolation_StderrDrainedSeparatelyAndInterruptedRunsNeverLeakToValidRun()
    {
        var pipe = NewPipeName();
        var pidCollector = CollectPidsAsync(pipe, expectedCount: 1, waitMs: 1500);
        Assert.Throws<InvalidOperationException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("partial-then-fail", "3", pipe), DefaultMaxBytes, 15, DefaultMemory, CancellationToken.None, out _));
        _ = await pidCollector;

        Assert.Throws<InvalidDataException>(() =>
            S2Guard.Run("dotnet", WorkerArgs("flood-stdout", "200000"), maxBytes: 4096, 15, DefaultMemory, CancellationToken.None, out _));

        var clean = S2Guard.Run("dotnet", WorkerArgs("stderr-and-ok"), DefaultMaxBytes, 15, DefaultMemory, CancellationToken.None, out _);
        Assert.Equal("{\"clean\":true,\"count\":42}", Encoding.UTF8.GetString(clean));
    }

    private static string NewPipeName() => $"s2guard-ag3-{Guid.NewGuid():N}";

    private static Task<List<int>> CollectPidsAsync(string pipeName, int expectedCount, int waitMs = 4000) =>
        Task.Run(async () =>
        {
            var pids = new List<int>(expectedCount);
            using var cts = new CancellationTokenSource(waitMs);
            try
            {
                while (pids.Count < expectedCount && !cts.IsCancellationRequested)
                {
                    using var server = new NamedPipeServerStream(
                        pipeName,
                        PipeDirection.In,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);
                    await server.WaitForConnectionAsync(cts.Token);
                    using var reader = new StreamReader(server, Encoding.ASCII);
                    var line = await reader.ReadLineAsync(cts.Token);
                    if (int.TryParse(line, out var pid))
                        pids.Add(pid);
                }
            }
            catch (OperationCanceledException)
            {
            }
            return pids;
        });

    private static void AssertAllProcessesTerminated(IEnumerable<int> pids)
    {
        foreach (var pid in pids)
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                Assert.True(proc.WaitForExit(1000), $"Expected PID {pid} to be terminated by S2Guard Job Object.");
            }
            catch (ArgumentException)
            {
            }
        }
    }
}
