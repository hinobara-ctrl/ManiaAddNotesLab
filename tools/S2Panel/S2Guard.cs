using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Unicode;
using Microsoft.Win32.SafeHandles;

// Standalone Windows S2 resource supervisor. Enforces wall-clock deadline,
// process-tree committed memory (Job Object + IOCP), stdout byte ceiling,
// external cancellation, UTF-8 validity, and exit-0 publication barrier.
internal static class S2Guard
{
    private const int StateNone = 0;
    private const int StateCancelled = 1;
    private const int StateTimedOut = 2;
    private const int StateMemoryExceeded = 3;
    private const int StateOutputExceeded = 4;
    private const int StateWorkerFailed = 5;

    private const int JobObjectBasicAccountingInformation = 1;
    private const int JobObjectAssociateCompletionPortInformation = 7;
    private const int JobObjectExtendedLimitInformation = 9;

    private const uint JobObjectLimitJobMemory = 0x00000200;
    private const uint JobObjectLimitKillOnJobClose = 0x00002000;

    private const uint JobMsgActiveProcessZero = 4;
    private const uint JobMsgProcessMemoryLimit = 9;
    private const uint JobMsgJobMemoryLimit = 10;

    private const uint Infinite = 0xFFFFFFFF;
    private const uint TerminatedExitCode = 0xC000013A;

    public static byte[] Run(
        string executable,
        string[] args,
        int maxBytes,
        int seconds,
        long memoryBytes,
        CancellationToken cancellation, out ulong peakBytes)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("S2Guard requires Windows Job Objects.");
        ArgumentException.ThrowIfNullOrWhiteSpace(executable);
        ArgumentNullException.ThrowIfNull(args);
        for (var i = 0; i < args.Length; i++)
            ArgumentNullException.ThrowIfNull(args[i]);
        ArgumentOutOfRangeException.ThrowIfNegative(maxBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(memoryBytes);
        cancellation.ThrowIfCancellationRequested();

        using var iocp = new WinHandle(CreateIoCompletionPort(new IntPtr(-1), IntPtr.Zero, 0, 1));
        if (iocp.IsInvalid)
            throw new InvalidOperationException($"CreateIoCompletionPort failed ({Marshal.GetLastWin32Error()}).");

        using var job = new WinHandle(CreateJobObjectW(IntPtr.Zero, null));
        if (job.IsInvalid)
            throw new InvalidOperationException($"CreateJobObjectW failed ({Marshal.GetLastWin32Error()}).");

        var portInfo = new JOBOBJECT_ASSOCIATE_COMPLETION_PORT
        {
            CompletionKey = new IntPtr(1),
            CompletionPort = iocp.DangerousGetHandle()
        };
        if (!SetInformationJobObjectPort(
                job.DangerousGetHandle(),
                JobObjectAssociateCompletionPortInformation,
                ref portInfo,
                (uint)Marshal.SizeOf<JOBOBJECT_ASSOCIATE_COMPLETION_PORT>()))
        {
            throw new InvalidOperationException($"Job IOCP association failed ({Marshal.GetLastWin32Error()}).");
        }

        var limitInfo = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            BasicLimitInformation = new JOBOBJECT_BASIC_LIMIT_INFORMATION
            {
                LimitFlags = JobObjectLimitKillOnJobClose | JobObjectLimitJobMemory
            },
            JobMemoryLimit = checked((nuint)memoryBytes)
        };
        if (!SetInformationJobObject(
                job.DangerousGetHandle(),
                JobObjectExtendedLimitInformation,
                ref limitInfo,
                (uint)Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>()))
        {
            throw new InvalidOperationException($"Job limit configuration failed ({Marshal.GetLastWin32Error()}).");
        }

        var breachState = StateNone;
        using var activeZeroEvent = new ManualResetEventSlim(false);
        var jobRaw = job.DangerousGetHandle();
        var iocpRaw = iocp.DangerousGetHandle();

        var iocpThread = new Thread(() =>
        {
            while (GetQueuedCompletionStatus(iocpRaw, out var msg, out var key, out _, Infinite))
            {
                if (key == 0)
                    break;
                if (msg is JobMsgJobMemoryLimit or JobMsgProcessMemoryLimit)
                {
                    Interlocked.CompareExchange(ref breachState, StateMemoryExceeded, StateNone);
                    TerminateJobObject(jobRaw, TerminatedExitCode);
                }
                else if (msg == JobMsgActiveProcessZero)
                {
                    activeZeroEvent.Set();
                }
            }
        })
        {
            IsBackground = true,
            Name = "S2Guard.IOCP"
        };
        iocpThread.Start();

        try
        {
            var clock = Stopwatch.StartNew();
            var psi = new ProcessStartInfo(executable)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            for (var i = 0; i < args.Length; i++)
                psi.ArgumentList.Add(args[i]);

            using var process = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start S2 worker process.");


            if (!AssignProcessToJobObject(jobRaw, process.SafeHandle))
            {
                var err = Marshal.GetLastWin32Error();
                TryKill(process);
                throw new InvalidOperationException($"AssignProcessToJobObject failed ({err}).");
            }

            using var cancelReg = cancellation.Register(() =>
            {
                if (Interlocked.CompareExchange(ref breachState, StateCancelled, StateNone) == StateNone)
                    TerminateJobObject(jobRaw, TerminatedExitCode);
            });

            var remaining = TimeSpan.FromSeconds(seconds) - clock.Elapsed;
            if (remaining <= TimeSpan.Zero) throw new TimeoutException();
            using var deadlineTimer = new Timer(_ =>
            {
                if (Interlocked.CompareExchange(ref breachState, StateTimedOut, StateNone) == StateNone)
                    TerminateJobObject(jobRaw, TerminatedExitCode);
            }, null, remaining, Timeout.InfiniteTimeSpan);

            // Trusted S2 child must wait for this byte before opening the manifest.
            process.StandardInput.BaseStream.WriteByte(1);
            process.StandardInput.Close();
            byte[]? capturedStdout = null;

            var stdoutTask = Task.Run(() =>
            {
                var stream = process.StandardOutput.BaseStream;
                using var buffer = new MemoryStream(Math.Min(maxBytes, 4096));
                var scratch = new byte[8192];
                var total = 0;
                while (true)
                {
                    var read = stream.Read(scratch, 0, scratch.Length);
                    if (read <= 0)
                        break;
                    if (total > maxBytes - read)
                    {
                        Interlocked.CompareExchange(ref breachState, StateOutputExceeded, StateNone);
                        TerminateJobObject(jobRaw, TerminatedExitCode);
                        return;
                    }
                    buffer.Write(scratch, 0, read);
                    total += read;
                }
                if (Volatile.Read(ref breachState) == StateNone)
                    capturedStdout = buffer.ToArray();
            });

            var stderrTask = Task.Run(() =>
            {
                var stream = process.StandardError.BaseStream;
                var scratch = new byte[4096];
                while (stream.Read(scratch, 0, scratch.Length) > 0)
                {
                    // Drain and isolate stderr so pipes cannot deadlock and stdout stays pure.
                }
            });

            var exitTask = Task.Run(() =>
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                {
                    Interlocked.CompareExchange(ref breachState, StateWorkerFailed, StateNone);
                    TerminateJobObject(jobRaw, TerminatedExitCode);
                }
            });

            Task.WaitAll([exitTask, stdoutTask, stderrTask]);


            while (!activeZeroEvent.Wait(25))
                if (QueryActiveProcesses(jobRaw) == 0) break;

            deadlineTimer.DisposeAsync().AsTask().GetAwaiter().GetResult();
            cancelReg.Dispose();

            // Drain any already-queued IOCP notifications before final verdict.
            PostQueuedCompletionStatus(iocpRaw, 0, 0, IntPtr.Zero);
            iocpThread.Join();

            peakBytes = QueryPeakJobMemory(jobRaw);
            if (peakBytes == 0 || peakBytes > (ulong)memoryBytes)
                Interlocked.CompareExchange(ref breachState, StateMemoryExceeded, StateNone);

            if (clock.Elapsed >= TimeSpan.FromSeconds(seconds))
                Interlocked.CompareExchange(ref breachState, StateTimedOut, StateNone);
            var finalState = Volatile.Read(ref breachState);
            switch (finalState)
            {
                case StateCancelled:
                    throw new OperationCanceledException(cancellation);
                case StateTimedOut:
                    throw new TimeoutException($"S2 worker exceeded wall-clock limit of {seconds}s.");
                case StateMemoryExceeded:
                    throw new InvalidOperationException($"S2 job tree exceeded memory limit of {memoryBytes} bytes.");
                case StateOutputExceeded:
                    throw new InvalidDataException($"S2 worker output exceeded {maxBytes} bytes.");
                case StateWorkerFailed:
                    throw new InvalidOperationException($"S2 worker failed with exit code {process.ExitCode}.");
            }

            cancellation.ThrowIfCancellationRequested();

            if (process.ExitCode != 0)
                throw new InvalidOperationException($"S2 worker exited with non-zero code {process.ExitCode}.");

            var result = capturedStdout ?? [];
            if (!Utf8.IsValid(result))
                throw new InvalidDataException("S2 worker emitted invalid UTF-8 on stdout.");

            return result;
        }
        finally
        {
            TerminateJobObject(jobRaw, TerminatedExitCode);
            if (iocpThread.IsAlive)
            {
                PostQueuedCompletionStatus(iocpRaw, 0, 0, IntPtr.Zero);
                iocpThread.Join(2000);
            }
        }
    }

    private static void TryKill(Process process)
    {
        try { process.Kill(entireProcessTree: true); } catch { }
    }

    private static uint QueryActiveProcesses(IntPtr jobHandle)
    {
        return QueryInformationJobObject(
            jobHandle,
            JobObjectBasicAccountingInformation,
            out var info,
            (uint)Marshal.SizeOf<JOBOBJECT_BASIC_ACCOUNTING_INFORMATION>(),
            out _)
            ? info.ActiveProcesses
            : throw new InvalidOperationException("Job accounting unavailable.");
    }

    private static ulong QueryPeakJobMemory(IntPtr jobHandle)
    {
        return QueryInformationJobObjectExtended(
            jobHandle,
            JobObjectExtendedLimitInformation,
            out var info,
            (uint)Marshal.SizeOf<JOBOBJECT_EXTENDED_LIMIT_INFORMATION>(),
            out _)
            ? info.PeakJobMemoryUsed
            : throw new InvalidOperationException("Job accounting unavailable.");
    }

    private sealed class WinHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        public WinHandle(IntPtr handle) : base(true) => SetHandle(handle);
        protected override bool ReleaseHandle() => CloseHandle(handle);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_LIMIT_INFORMATION
    {
        public long PerProcessUserTimeLimit;
        public long PerJobUserTimeLimit;
        public uint LimitFlags;
        public nuint MinimumWorkingSetSize;
        public nuint MaximumWorkingSetSize;
        public uint ActiveProcessLimit;
        public nuint Affinity;
        public uint PriorityClass;
        public uint SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IO_COUNTERS
    {
        public ulong ReadOperationCount;
        public ulong WriteOperationCount;
        public ulong OtherOperationCount;
        public ulong ReadTransferCount;
        public ulong WriteTransferCount;
        public ulong OtherTransferCount;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
    {
        public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
        public IO_COUNTERS IoInfo;
        public nuint ProcessMemoryLimit;
        public nuint JobMemoryLimit;
        public nuint PeakProcessMemoryUsed;
        public nuint PeakJobMemoryUsed;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_ASSOCIATE_COMPLETION_PORT
    {
        public IntPtr CompletionKey;
        public IntPtr CompletionPort;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JOBOBJECT_BASIC_ACCOUNTING_INFORMATION
    {
        public long TotalUserTime;
        public long TotalKernelTime;
        public long ThisPeriodTotalUserTime;
        public long ThisPeriodTotalKernelTime;
        public uint TotalPageFaultCount;
        public uint TotalProcesses;
        public uint ActiveProcesses;
        public uint TotalTerminatedProcesses;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateJobObjectW(IntPtr lpJobAttributes, string? lpName);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(IntPtr hJob, SafeProcessHandle hProcess);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool TerminateJobObject(IntPtr hJob, uint uExitCode);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(
        IntPtr hJob,
        int JobObjectInfoClass,
        ref JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo,
        uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", EntryPoint = "SetInformationJobObject", SetLastError = true)]
    private static extern bool SetInformationJobObjectPort(
        IntPtr hJob,
        int JobObjectInfoClass,
        ref JOBOBJECT_ASSOCIATE_COMPLETION_PORT lpJobObjectInfo,
        uint cbJobObjectInfoLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool QueryInformationJobObject(
        IntPtr hJob,
        int JobObjectInfoClass,
        out JOBOBJECT_BASIC_ACCOUNTING_INFORMATION lpJobObjectInfo,
        uint cbJobObjectInfoLength,
        out uint lpReturnLength);

    [DllImport("kernel32.dll", EntryPoint = "QueryInformationJobObject", SetLastError = true)]
    private static extern bool QueryInformationJobObjectExtended(
        IntPtr hJob,
        int JobObjectInfoClass,
        out JOBOBJECT_EXTENDED_LIMIT_INFORMATION lpJobObjectInfo,
        uint cbJobObjectInfoLength,
        out uint lpReturnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateIoCompletionPort(
        IntPtr FileHandle,
        IntPtr ExistingCompletionPort,
        nuint CompletionKey,
        uint NumberOfConcurrentThreads);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetQueuedCompletionStatus(
        IntPtr CompletionPort,
        out uint lpNumberOfBytesTransferred,
        out nuint lpCompletionKey,
        out IntPtr lpOverlapped,
        uint dwMilliseconds);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool PostQueuedCompletionStatus(
        IntPtr CompletionPort,
        uint dwNumberOfBytesTransferred,
        nuint dwCompletionKey,
        IntPtr lpOverlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);
}
