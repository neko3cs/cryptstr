using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

using Shouldly;

namespace CryptStr.Tests;

[Trait("Category", "System")]
public class CliSystemTests
{
    private static readonly string CryptStrDllPath = Path.Combine(AppContext.BaseDirectory, "CryptStr.dll");

    [Fact]
    public void SC001_ShouldGenerateKeyAndRoundTripPlainTextWithDefaultAlgorithm()
    {
        WithTempDirectory(tempDir =>
        {
            var genResult = RunCli(tempDir, "gen");
            genResult.ExitCode.ShouldBe(0);
            genResult.StdOut.ShouldBeEmpty();
            genResult.StdErr.ShouldBeEmpty();

            var keyFilePath = Path.Combine(tempDir, "cryptstr.json");
            File.Exists(keyFilePath).ShouldBeTrue();

            var keyFileBytes = File.ReadAllBytes(keyFilePath);
            keyFileBytes.ShouldNotBeEmpty();
            (keyFileBytes.Length >= 3 && keyFileBytes[0] == 0xEF && keyFileBytes[1] == 0xBB && keyFileBytes[2] == 0xBF)
                .ShouldBeFalse();

            using var doc = JsonDocument.Parse(File.ReadAllText(keyFilePath));
            var key = doc.RootElement.GetProperty("Key").GetString()!;
            var iv = doc.RootElement.GetProperty("IV").GetString()!;
            Convert.FromBase64String(key).Length.ShouldBe(32);
            Convert.FromBase64String(iv).Length.ShouldBe(16);

            const string plainText = "こんにちは、CryptStr!";
            var encResult = RunCli(tempDir, "enc", plainText, "-k", key, "-v", iv);
            encResult.ExitCode.ShouldBe(0);
            encResult.StdErr.ShouldBeEmpty();
            encResult.StdOut.ShouldNotBeNullOrEmpty();
            encResult.StdOut.ShouldNotEndWith("\n");
            encResult.StdOut.ShouldNotEndWith("\r");
            Convert.FromBase64String(encResult.StdOut).Length.ShouldBeGreaterThan(0);

            var decResult = RunCli(tempDir, "dec", encResult.StdOut, "-k", key, "-v", iv);
            decResult.ExitCode.ShouldBe(0);
            decResult.StdErr.ShouldBeEmpty();
            decResult.StdOut.ShouldBe(plainText);

            Directory.GetFiles(tempDir).ShouldBe([keyFilePath]);
        });
    }

    [Fact]
    public void SC001_ShouldOverwriteExistingCryptStrJsonWithoutConfirmation()
    {
        WithTempDirectory(tempDir =>
        {
            var keyFilePath = Path.Combine(tempDir, "cryptstr.json");
            File.WriteAllText(keyFilePath, "{\"Key\":\"old\",\"IV\":\"old\"}");

            var genResult = RunCli(tempDir, "gen");
            genResult.ExitCode.ShouldBe(0);
            genResult.StdOut.ShouldBeEmpty();

            using var doc = JsonDocument.Parse(File.ReadAllText(keyFilePath));
            var newKey = doc.RootElement.GetProperty("Key").GetString()!;
            var newIv = doc.RootElement.GetProperty("IV").GetString()!;
            newKey.ShouldNotBe("old");
            newIv.ShouldNotBe("old");
            Convert.FromBase64String(newKey).Length.ShouldBe(32);
            Convert.FromBase64String(newIv).Length.ShouldBe(16);
        });
    }

    [Fact]
    public void SC001_ShouldFailAndNotCreateKeyFile_WhenAlgorithmIsUnsupported()
    {
        WithTempDirectory(tempDir =>
        {
            var result = RunCli(tempDir, "gen", "-a", "aes256");

            result.ExitCode.ShouldNotBe(0);
            result.StdOut.ShouldContain("Specified algorithms is not support.");
            result.StdOut.ShouldContain("AES256");
            result.StdOut.ShouldContain("TripleDES");
            result.StdOut.ShouldContain("DES");
            File.Exists(Path.Combine(tempDir, "cryptstr.json")).ShouldBeFalse();
        });
    }

    [Theory]
    [InlineData(nameof(SupportAlgorithms.TripleDES))]
    [InlineData(nameof(SupportAlgorithms.DES))]
    public void SC002_ShouldGenerateAndRoundTripWithExplicitLegacyAlgorithm(string algorithm)
    {
        WithTempDirectory(tempDir =>
        {
            var genResult = RunCli(tempDir, "gen", "--algorithms", algorithm);
            genResult.ExitCode.ShouldBe(0);
            genResult.StdOut.ShouldBeEmpty();

            using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(tempDir, "cryptstr.json")));
            var key = doc.RootElement.GetProperty("Key").GetString()!;
            var iv = doc.RootElement.GetProperty("IV").GetString()!;

            const string plainText = "legacy-secret";
            var encResult = RunCli(tempDir, "enc", plainText, "--key", key, "--iv", iv, "--algorithms", algorithm);
            encResult.ExitCode.ShouldBe(0);
            encResult.StdOut.ShouldNotBeNullOrEmpty();
            encResult.StdOut.ShouldNotEndWith("\n");

            var decResult = RunCli(tempDir, "dec", encResult.StdOut, "-k", key, "-v", iv, "-a", algorithm);
            decResult.ExitCode.ShouldBe(0);
            decResult.StdOut.ShouldBe(plainText);
        });
    }

    [Fact]
    public void SC002_ShouldFailWithDiagnosticOnStdout_WhenRequiredOptionsAreMissing()
    {
        WithTempDirectory(tempDir =>
        {
            var result = RunCli(tempDir, "enc", "hello");

            result.ExitCode.ShouldNotBe(0);
            result.StdOut.ShouldNotBeNullOrWhiteSpace();
            result.StdErr.ShouldBeEmpty();
        });
    }

    [Fact]
    public void SC002_ShouldFailWithDiagnosticOnStdout_WhenBase64InputIsInvalid()
    {
        WithTempDirectory(tempDir =>
        {
            var result = RunCli(tempDir, "dec", "!!!", "-k", "!!!", "-v", "!!!", "-a", nameof(SupportAlgorithms.DES));

            result.ExitCode.ShouldNotBe(0);
            result.StdOut.ShouldNotBeNullOrWhiteSpace();
            result.StdErr.ShouldBeEmpty();
        });
    }

    [Theory]
    [InlineData()]
    [InlineData("enc")]
    [InlineData("dec")]
    public void Cli_ShouldPrintUsageAndExitZero_WhenInvokedWithoutArguments(params string[] args)
    {
        WithTempDirectory(tempDir =>
        {
            var result = RunCli(tempDir, args);

            result.ExitCode.ShouldBe(0);
            result.StdOut.ShouldContain("Usage:");
            result.StdErr.ShouldBeEmpty();
        });
    }

    private static (int ExitCode, string StdOut, string StdErr) RunCli(string workingDirectory, params string[] args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };

        startInfo.ArgumentList.Add(CryptStrDllPath);
        foreach (var arg in args)
        {
            startInfo.ArgumentList.Add(arg);
        }

        using var process = Process.Start(startInfo);
        process.ShouldNotBeNull();

        var stdOut = process.StandardOutput.ReadToEnd();
        var stdErr = process.StandardError.ReadToEnd();
        process.WaitForExit();

        return (process.ExitCode, stdOut, stdErr);
    }

    private static void WithTempDirectory(Action<string> action)
    {
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            action(tempDir);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
