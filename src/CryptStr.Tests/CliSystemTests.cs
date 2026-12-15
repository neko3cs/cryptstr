using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

using Shouldly;

namespace CryptStr.Tests;

public class CliSystemTests
{
    private static readonly string CryptStrDllPath = Path.Combine(AppContext.BaseDirectory, "CryptStr.dll");

    [Trait("Category", "System")]
    public class SC001_新規鍵生成から文字列の暗号化と復号まで行う
    {
        [Fact]
        public void 既定のAES256で鍵ファイルを生成し暗号化と復号を末尾改行なしで往復できる()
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
        public void 既存のcryptstr_jsonがある状態でgenを実行すると確認なしで上書きされる()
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
        public void 未対応アルゴリズムでgenを実行すると非0で失敗し鍵ファイルを作成しない()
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
    }

    [Trait("Category", "System")]
    public class SC002_過去アルゴリズムで暗号化した文字列を復元する
    {
        [Theory]
        [InlineData(nameof(SupportAlgorithms.TripleDES))]
        [InlineData(nameof(SupportAlgorithms.DES))]
        public void TripleDESやDESを明示指定して鍵生成と暗号化と復号を往復できる(string algorithm)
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
        public void 必須オプションが不足している場合は診断を標準出力へ書き非0で失敗する()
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
        public void 不正なBase64を入力した場合は診断を標準出力へ書き非0で失敗する()
        {
            WithTempDirectory(tempDir =>
            {
                var result = RunCli(tempDir, "dec", "!!!", "-k", "!!!", "-v", "!!!", "-a", nameof(SupportAlgorithms.DES));

                result.ExitCode.ShouldNotBe(0);
                result.StdOut.ShouldNotBeNullOrWhiteSpace();
                result.StdErr.ShouldBeEmpty();
            });
        }
    }

    [Trait("Category", "System")]
    public class コマンドラインインターフェースのヘルプ挙動
    {
        [Theory]
        [InlineData()]
        [InlineData("enc")]
        [InlineData("dec")]
        public void 引数なしで起動するとUsageを標準出力へ書き終了コード0で終了する(params string[] args)
        {
            WithTempDirectory(tempDir =>
            {
                var result = RunCli(tempDir, args);

                result.ExitCode.ShouldBe(0);
                result.StdOut.ShouldContain("Usage:");
                result.StdErr.ShouldBeEmpty();
            });
        }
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
