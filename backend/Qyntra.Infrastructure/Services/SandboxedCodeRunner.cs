using System.Diagnostics;
using System.Text;
using Qyntra.Application.DTOs;
using Qyntra.Application.Interfaces;

namespace Qyntra.Infrastructure.Services;

/// <summary>
/// Executes user code in an isolated ephemeral working directory and separate OS child process
/// with strict wall-clock timeouts. Never executes user code inside the ASP.NET Core process.
/// </summary>
public class SandboxedCodeRunner : ISandboxedCodeRunner
{
    public async Task<CodingSubmissionResultDto> ExecuteAsync(
        string language,
        string sourceCode,
        List<(string Input, string Expected)> testCases,
        int timeLimitMs)
    {
        var normalizedLang = language.Trim().ToLowerInvariant();
        var tempDir = Path.Combine(Path.GetTempPath(), "qyntra_sandbox", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var (fileName, compileCmd, runCmd, runArgsPrefix) = PrepareRuntime(normalizedLang, tempDir, sourceCode);

            if (compileCmd != null)
            {
                var (ok, _, compileErr, _) = await RunProcessAsync(compileCmd.Value.Exe, compileCmd.Value.Args, tempDir, null, 8000);
                if (!ok)
                {
                    return new CodingSubmissionResultDto(
                        null,
                        "CompilationError",
                        0,
                        testCases.Count,
                        0,
                        null,
                        string.IsNullOrWhiteSpace(compileErr) ? "Compilation failed." : compileErr.Trim(),
                        new List<TestCaseResultDto>(),
                        DateTime.UtcNow
                    );
                }
            }

            var results = new List<TestCaseResultDto>();
            var totalTime = 0;
            var passedCount = 0;
            string overallStatus = "Accepted";
            string? firstError = null;

            for (int i = 0; i < testCases.Count; i++)
            {
                var tc = testCases[i];
                var (ok, stdout, stderr, elapsedMs) = await RunProcessAsync(runCmd, runArgsPrefix, tempDir, tc.Input, Math.Clamp(timeLimitMs, 1000, 5000));
                totalTime += elapsedMs;

                var actual = NormalizeOutput(stdout);
                var expected = NormalizeOutput(tc.Expected);

                if (!ok)
                {
                    overallStatus = stderr.Contains("timed out", StringComparison.OrdinalIgnoreCase)
                        ? "TimeLimitExceeded"
                        : "RuntimeError";
                    firstError ??= stderr;
                    results.Add(new TestCaseResultDto(i + 1, tc.Input, expected, actual, false, elapsedMs, stderr));
                }
                else
                {
                    var passed = string.Equals(actual, expected, StringComparison.Ordinal);
                    if (passed) passedCount++;
                    else if (overallStatus == "Accepted") overallStatus = "WrongAnswer";

                    results.Add(new TestCaseResultDto(i + 1, tc.Input, expected, actual, passed, elapsedMs, null));
                }
            }

            return new CodingSubmissionResultDto(
                null,
                overallStatus,
                passedCount,
                testCases.Count,
                totalTime,
                results.FirstOrDefault()?.ActualOutput,
                firstError,
                results,
                DateTime.UtcNow
            );
        }
        finally
        {
            try
            {
                if (Directory.Exists(tempDir))
                    Directory.Delete(tempDir, recursive: true);
            }
            catch { /* best-effort cleanup */ }
        }
    }

    private static (string FilePath, (string Exe, string Args)? CompileCmd, string RunExe, string RunArgs) PrepareRuntime(
        string language, string tempDir, string sourceCode)
    {
        switch (language)
        {
            case "javascript":
            case "js":
            {
                var path = Path.Combine(tempDir, "solution.js");
                File.WriteAllText(path, sourceCode, Encoding.UTF8);
                return (path, null, "node", $"\"{path}\"");
            }
            case "python":
            case "py":
            {
                var path = Path.Combine(tempDir, "solution.py");
                File.WriteAllText(path, sourceCode, Encoding.UTF8);
                return (path, null, "python", $"\"{path}\"");
            }
            case "csharp":
            case "c#":
            case "cs":
            {
                // Single-file execution via dotnet script / temp console project
                var csproj = Path.Combine(tempDir, "Solution.csproj");
                var program = Path.Combine(tempDir, "Program.cs");
                File.WriteAllText(csproj, """
                    <Project Sdk="Microsoft.NET.Sdk">
                      <PropertyGroup>
                        <OutputType>Exe</OutputType>
                        <TargetFramework>net10.0</TargetFramework>
                        <ImplicitUsings>enable</ImplicitUsings>
                        <Nullable>enable</Nullable>
                      </PropertyGroup>
                    </Project>
                    """, Encoding.UTF8);
                File.WriteAllText(program, sourceCode, Encoding.UTF8);
                var dllPath = Path.Combine(tempDir, "out", "Solution.dll");
                return (program, ("dotnet", $"build \"{csproj}\" -c Release -o \"{Path.Combine(tempDir, "out")}\" --nologo -v q"), "dotnet", $"\"{dllPath}\"");
            }
            default:
                throw new InvalidOperationException($"Language '{language}' is not configured in the local sandbox runner. Supported: javascript, python, csharp.");
        }
    }

    private static async Task<(bool Success, string Stdout, string Stderr, int ElapsedMs)> RunProcessAsync(
        string exe, string args, string workingDir, string? stdin, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = args,
                WorkingDirectory = workingDir,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        try
        {
            process.Start();
            if (stdin != null)
            {
                await process.StandardInput.WriteAsync(stdin);
            }
            process.StandardInput.Close();

            var stdoutTask = process.StandardOutput.ReadToEndAsync();
            var stderrTask = process.StandardError.ReadToEndAsync();

            using var cts = new CancellationTokenSource(timeoutMs);
            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                try { process.Kill(entireProcessTree: true); } catch { }
                sw.Stop();
                return (false, string.Empty, $"Execution timed out after {timeoutMs}ms.", (int)sw.ElapsedMilliseconds);
            }

            sw.Stop();
            var stdout = await stdoutTask;
            var stderr = await stderrTask;
            return (process.ExitCode == 0, stdout, stderr, (int)sw.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return (false, string.Empty, $"Sandbox runtime unavailable ({ex.Message}).", (int)sw.ElapsedMilliseconds);
        }
    }

    private static string NormalizeOutput(string value) =>
        string.Join("\n", value.Replace("\r\n", "\n").Trim().Split('\n').Select(l => l.TrimEnd()));
}
