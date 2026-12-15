using System;
using System.IO;
using System.Text.Json;

using Shouldly;

namespace CryptStr.Tests;

public class ProgramTests
{
    [Fact]
    public void Main_ShouldCreateCryptStrJsonForDefaultAlgorithm()
    {
        var originalCurrentDirectory = Directory.GetCurrentDirectory();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);

            Program.Main(["gen"]);

            var filePath = Path.Combine(temporaryDirectory, "cryptstr.json");
            File.Exists(filePath).ShouldBeTrue();

            using var document = JsonDocument.Parse(File.ReadAllText(filePath));
            Convert.FromBase64String(document.RootElement.GetProperty("Key").GetString()!).Length.ShouldBe(32);
            Convert.FromBase64String(document.RootElement.GetProperty("IV").GetString()!).Length.ShouldBe(16);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalCurrentDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void Main_ShouldOverwriteExistingCryptStrJsonWithoutConfirmation()
    {
        var originalCurrentDirectory = Directory.GetCurrentDirectory();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);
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
        }
        finally
        {
            Directory.SetCurrentDirectory(originalCurrentDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Theory]
    [InlineData(nameof(SupportAlgorithms.AES256), 32, 16)]
    [InlineData(nameof(SupportAlgorithms.TripleDES), 24, 8)]
    [InlineData(nameof(SupportAlgorithms.DES), 8, 8)]
    public void Main_ShouldCreateCryptStrJsonWithExpectedLengthsForAlgorithm(
        string algorithm,
        int expectedKeyLength,
        int expectedIvLength
    )
    {
        var originalCurrentDirectory = Directory.GetCurrentDirectory();
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporaryDirectory);

        try
        {
            Directory.SetCurrentDirectory(temporaryDirectory);

            Program.Main(["gen", "-a", algorithm]);

            var filePath = Path.Combine(temporaryDirectory, "cryptstr.json");
            File.Exists(filePath).ShouldBeTrue();

            using var document = JsonDocument.Parse(File.ReadAllText(filePath));
            Convert.FromBase64String(document.RootElement.GetProperty("Key").GetString()!).Length.ShouldBe(expectedKeyLength);
            Convert.FromBase64String(document.RootElement.GetProperty("IV").GetString()!).Length.ShouldBe(expectedIvLength);
        }
        finally
        {
            Directory.SetCurrentDirectory(originalCurrentDirectory);
            Directory.Delete(temporaryDirectory, recursive: true);
        }
    }

    [Fact]
    public void Encrypt_ShouldWriteEncryptedValueToConsole()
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
    public void Decrypt_ShouldWritePlainTextToConsole()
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
    public void Encrypt_ShouldThrowForUnsupportedAlgorithm()
    {
        var exception = Should.Throw<ArgumentException>(() =>
            Program.Encrypt("hello world", "unused", "unused", "Unsupported")
        );

        exception.ParamName.ShouldBe("algorithm");
        exception.Message.ShouldContain("Unsupported algorithms.");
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
