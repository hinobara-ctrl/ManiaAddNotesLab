using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
return ExploratoryCli.MainCommand(args);

internal static class ExploratoryCli
{
    internal static int MainCommand(string[] args)
    {
        try
        {
            if (args.Length == 0 || args.SequenceEqual(new[] { "--help" }))
            {
                Console.WriteLine("EXPLORATORY / NON-OFFICIAL; no official recertification or authority.");
                Console.WriteLine("--self-test --repository-root <repository> (synthetic only)");
                Console.WriteLine("--run-exploratory --repository-root <repository> --corpus-root <root> --output <new-directory>");
                return 0;
            }
            if (args.Length == 3 && args[0] == "--self-test" && args[1] == "--repository-root")
                return SyntheticChecks.Run(args[2]);
            if (args.Length != 7 || args[0] != "--run-exploratory")
                throw new ArgumentException("An explicit supported mode and exact arguments are required.");
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 1; i < args.Length; i += 2)
            {
                if (args[i] is not ("--repository-root" or "--corpus-root" or "--output")
                    || string.IsNullOrWhiteSpace(args[i + 1]) || !values.TryAdd(args[i], args[i + 1]))
                    throw new ArgumentException("Unknown, empty or duplicate option.");
            }
            Console.WriteLine("EXPLORATORY / NON-OFFICIAL — one scientific pass; no official recertification.");
            var plan = ExploratoryInputs.FromFrozenRepository(values["--repository-root"]);
            ExploratoryOutput.ValidateDestination(values["--corpus-root"], values["--output"]);
            var run = ExploratoryInputs.Evaluate(values["--corpus-root"], plan,
                Lane0CorrectiveSuccessorEvaluationRunner.EvaluateScience);
            ExploratoryOutput.Write(values["--output"], plan, run);
            Console.WriteLine($"EXPLORATORY outcome={run.Science.Outcome}; " +
                $"physical={run.Admission.Evidence.Length}; unique={run.Admission.Inputs.Length}");
            return run.Science.Outcome == "INVALID" || run.Science.ResearchRngCalls != 0
                || !run.Science.InputsUnchanged || run.Science.BehaviorChanged ? 2 : 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"EXPLORATORY / NON-OFFICIAL FAILED: {exception.Message}");
            return 1;
        }
    }
}
