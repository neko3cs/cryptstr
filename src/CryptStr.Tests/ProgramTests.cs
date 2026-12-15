using System;
using System.IO;
using System.Text.Json;

using Shouldly;

namespace CryptStr.Tests;

public class ProgramTests
{
    public class 鍵とIVを生成してcryptstr_jsonへ書き込む
    {
        [Fact]
        public void アルゴリズム指定を省略すると既定のAES256でcryptstr_jsonを作成する()
        {
            WithTemporaryCurrentDirectory(temporaryDirectory =>
            {
                Program.Main(["gen"]);

                var filePath = Path.Combine(temporaryDirectory, "cryptstr.json");
                File.Exists(filePath).ShouldBeTrue();

                using var document = JsonDocument.Parse(File.ReadAllText(filePath));
                Convert.FromBase64String(document.RootElement.GetProperty("Key").GetString()!).Length.ShouldBe(32);
                Convert.FromBase64String(document.RootElement.GetProperty("IV").GetString()!).Length.ShouldBe(16);
            });
        }

        [Fact]
        public void 既存のcryptstr_jsonがある場合は確認なしで新しい鍵とIVへ上書きする()
        {
            WithTemporaryCurrentDirectory(temporaryDirectory =>
            {
                var filePath = Path.Combine(temporaryDirectory, "cryptstr.json");
                File.WriteAllText(filePath, "{\"Key\":\"old\",\"IV\":\"old\"}");

                Program.Main(["gen"]);

                using var document = JsonDocument.Parse(File.ReadAllText(filePath));
                var newKey = document.RootElement.GetProperty("Key").GetString()!;
                var newIv = document.RootElement.GetProperty("IV").GetString()!;

                newKey.ShouldNotBe("old");
                newIv.ShouldNotBe("old");
                Convert.FromBase64String(newKey).Length.ShouldBe(32);
                Convert.FromBase64String(newIv).Length.ShouldBe(16);
            });
        }

        [Theory]
        [InlineData(nameof(SupportAlgorithms.AES256), 32, 16)]
        [InlineData(nameof(SupportAlgorithms.TripleDES), 24, 8)]
        [InlineData(nameof(SupportAlgorithms.DES), 8, 8)]
        public void アルゴリズムを明示指定すると仕様どおりの鍵長とIV長でcryptstr_jsonを作成する(
            string algorithm,
            int expectedKeyLength,
            int expectedIvLength
        )
        {
            WithTemporaryCurrentDirectory(temporaryDirectory =>
            {
                Program.Main(["gen", "-a", algorithm]);

                var filePath = Path.Combine(temporaryDirectory, "cryptstr.json");
                File.Exists(filePath).ShouldBeTrue();

                using var document = JsonDocument.Parse(File.ReadAllText(filePath));
                Convert.FromBase64String(document.RootElement.GetProperty("Key").GetString()!).Length.ShouldBe(expectedKeyLength);
                Convert.FromBase64String(document.RootElement.GetProperty("IV").GetString()!).Length.ShouldBe(expectedIvLength);
            });
        }
    }

    public class 暗号化と復号の結果を末尾改行なしで標準出力へ書き出す
    {
        [Fact]
        public void 暗号化コマンドはBase64暗号文を末尾改行なしで標準出力へ書き終了コード0を返す()
        {
            var plainText = "hello world";
            var (key, iv) = TripleDESCryptor.Generate();
            var cryptor = new TripleDESCryptor(key, iv);
            var encrypted = cryptor.Encrypt(plainText);

            var (result, output) = CaptureConsoleOutput(() =>
                Program.Encrypt(plainText, key, iv, nameof(SupportAlgorithms.TripleDES))
            );

            result.ShouldBe(0);
            output.ShouldBe(encrypted);
            output.ShouldNotEndWith(Environment.NewLine);
        }

        [Fact]
        public void 復号コマンドは平文を末尾改行なしで標準出力へ書き終了コード0を返す()
        {
            var plainText = "hello world";
            var (key, iv) = TripleDESCryptor.Generate();
            var cryptor = new TripleDESCryptor(key, iv);
            var encrypted = cryptor.Encrypt(plainText);

            var (result, output) = CaptureConsoleOutput(() =>
                Program.Decrypt(encrypted, key, iv, nameof(SupportAlgorithms.TripleDES))
            );

            result.ShouldBe(0);
            output.ShouldBe(plainText);
            output.ShouldNotEndWith(Environment.NewLine);
        }

        [Fact]
        public void 未対応アルゴリズムを指定するとArgumentExceptionを送出する()
        {
            var exception = Should.Throw<ArgumentException>(() =>
                Program.Encrypt("hello world", "unused", "unused", "Unsupported")
            );

            exception.ParamName.ShouldBe("algorithm");
            exception.Message.ShouldContain("Unsupported algorithms.");
        }
    }

    private static void WithTemporaryCurrentDirectory(Action<string> action)
    {
        var originalCurrentDirectory = Directory.GetCurrentDirectory();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);
            action(temporaryDirectory);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalCurrentDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    private static (int Result, string Output) CaptureConsoleOutput(Func<int> action)
    {
        var originalOutput = Console.Out;
        using var stringWriter = new StringWriter();
        Console.SetOut(stringWriter);

        try
        {
            return (action(), stringWriter.ToString());
        }
        finally
        {
            Console.SetOut(originalOutput);
        }
    }
}
