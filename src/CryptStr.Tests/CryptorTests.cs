using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;

using Shouldly;

namespace CryptStr.Tests;

public class CryptorTests
{
    public static TheoryData<string> PlainTextValues => new()
    {
        string.Empty,
        "hello world",
        "1234567890",
        "こんにちは、CryptStr!",
        "line1\nline2\nline3",
        "symbols !@#$%^&*()_+-=[]{};':\",.<>/?\tend"
    };

    [Theory]
    [MemberData(nameof(PlainTextValues))]
    public void DESCryptor_ShouldRoundTripPlainText(string value)
    {
        var (key, iv) = DESCryptor.Generate();
        var cryptor = new DESCryptor(key, iv);

        var encrypted = cryptor.Encrypt(value);
        var decrypted = cryptor.Decrypt(encrypted);

        encrypted.ShouldNotBeNullOrEmpty();
        decrypted.ShouldBe(value);
    }

    [Theory]
    [MemberData(nameof(PlainTextValues))]
    public void TripleDESCryptor_ShouldRoundTripPlainText(string value)
    {
        var (key, iv) = TripleDESCryptor.Generate();
        var cryptor = new TripleDESCryptor(key, iv);

        var encrypted = cryptor.Encrypt(value);
        var decrypted = cryptor.Decrypt(encrypted);

        encrypted.ShouldNotBeNullOrEmpty();
        decrypted.ShouldBe(value);
    }

    [Theory]
    [MemberData(nameof(PlainTextValues))]
    public void AES256Cryptor_ShouldRoundTripPlainText(string value)
    {
        var (key, iv) = AES256Cryptor.Generate();
        var cryptor = new AES256Cryptor(key, iv);

        var encrypted = cryptor.Encrypt(value);
        var decrypted = cryptor.Decrypt(encrypted);

        encrypted.ShouldNotBeNullOrEmpty();
        decrypted.ShouldBe(value);
    }

    [Fact]
    public void DESGenerate_ShouldReturnBase64EncodedKeyAndIVWithExpectedLengths()
    {
        var (key, iv) = DESCryptor.Generate();

        Convert.FromBase64String(key).Length.ShouldBe(8);
        Convert.FromBase64String(iv).Length.ShouldBe(8);
    }

    [Fact]
    public void TripleDESGenerate_ShouldReturnBase64EncodedKeyAndIVWithExpectedLengths()
    {
        var (key, iv) = TripleDESCryptor.Generate();

        var keyBytes = Convert.FromBase64String(key);
        var ivBytes = Convert.FromBase64String(iv);

        keyBytes.Length.ShouldBe(24);
        ivBytes.Length.ShouldBe(8);
    }

    [Fact]
    public void AES256Generate_ShouldReturnBase64EncodedKeyAndIVWithExpectedLengths()
    {
        var (key, iv) = AES256Cryptor.Generate();

        Convert.FromBase64String(key).Length.ShouldBe(32);
        Convert.FromBase64String(iv).Length.ShouldBe(16);
    }

    [Theory]
    [InlineData(nameof(SupportAlgorithms.AES256))]
    [InlineData(nameof(SupportAlgorithms.TripleDES))]
    [InlineData(nameof(SupportAlgorithms.DES))]
    public void Decrypt_ShouldReturnEmptyString_WhenCipherTextIsEmpty(string algorithm)
    {
        var (key, iv) = AlgorithmRegistry.GenerateKeyAndIV(algorithm);
        var cryptor = AlgorithmRegistry.CreateCryptor(key, iv, algorithm);

        cryptor.Decrypt(string.Empty).ShouldBe(string.Empty);
    }

    [Fact]
    public void Decrypt_ShouldStripLeadingUtf8Bom()
    {
        var (key, iv) = AES256Cryptor.Generate();
        var cryptor = new AES256Cryptor(key, iv);

        var encrypted = cryptor.Encrypt("\uFEFFhello");

        cryptor.Decrypt(encrypted).ShouldBe("hello");
    }

    [Fact]
    public void Decrypt_ShouldReplaceInvalidUtf8BytesWithReplacementCharacter()
    {
        var (key, iv) = AES256Cryptor.Generate();
        byte[] invalidUtf8 = [0x80, 0x81];

        string cipherText;
        using (var aes = Aes.Create())
        using (var encryptor = aes.CreateEncryptor(Convert.FromBase64String(key), Convert.FromBase64String(iv)))
        using (var memoryStream = new MemoryStream())
        {
            using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
            {
                cryptoStream.Write(invalidUtf8, 0, invalidUtf8.Length);
                cryptoStream.FlushFinalBlock();
            }

            cipherText = Convert.ToBase64String(memoryStream.ToArray());
        }

        var cryptor = new AES256Cryptor(key, iv);

        cryptor.Decrypt(cipherText).ShouldBe("\uFFFD\uFFFD");
    }

    [Fact]
    public void EncryptAndDecrypt_ShouldAcceptWhitespaceInBase64Inputs()
    {
        var (key, iv) = AES256Cryptor.Generate();
        var keyWithWhitespace = $" {key[..8]}\t{key[8..16]}\r\n{key[16..]} ";
        var ivWithWhitespace = $"\n{iv[..8]} {iv[8..]}\t";

        var cryptor = new AES256Cryptor(keyWithWhitespace, ivWithWhitespace);
        var encrypted = cryptor.Encrypt("hello world");
        var cipherWithWhitespace = $"{encrypted[..8]} \t\r\n{encrypted[8..]}";

        cryptor.Decrypt(cipherWithWhitespace).ShouldBe("hello world");
    }

    [Theory]
    [InlineData(16)]
    [InlineData(24)]
    public void AES256Cryptor_ShouldAccept16And24ByteKeys(int keyByteLength)
    {
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(keyByteLength));
        var iv = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        var cryptor = new AES256Cryptor(key, iv);

        var encrypted = cryptor.Encrypt("hello aes");

        cryptor.Decrypt(encrypted).ShouldBe("hello aes");
    }

    [Fact]
    public void TripleDESCryptor_ShouldAccept16ByteKey()
    {
        using var tripleDes = TripleDES.Create();
        tripleDes.KeySize = 128;
        tripleDes.GenerateKey();
        tripleDes.GenerateIV();

        var key = Convert.ToBase64String(tripleDes.Key);
        var iv = Convert.ToBase64String(tripleDes.IV);
        Convert.FromBase64String(key).Length.ShouldBe(16);

        var cryptor = new TripleDESCryptor(key, iv);
        var encrypted = cryptor.Encrypt("hello 3des");

        cryptor.Decrypt(encrypted).ShouldBe("hello 3des");
    }

    [Fact]
    public void Constructor_ShouldThrowFormatException_WhenKeyOrIvIsInvalidBase64()
    {
        var (key, iv) = AES256Cryptor.Generate();

        Should.Throw<FormatException>(() => new AES256Cryptor("not-base64!!!", iv));
        Should.Throw<FormatException>(() => new AES256Cryptor(key, "not-base64!!!"));
    }

    [Fact]
    public void Decrypt_ShouldThrowFormatException_WhenCipherTextIsInvalidBase64()
    {
        var (key, iv) = AES256Cryptor.Generate();
        var cryptor = new AES256Cryptor(key, iv);

        Should.Throw<FormatException>(() => cryptor.Decrypt("not-base64!!!"));
    }

    [Fact]
    public void EncryptAndDecrypt_ShouldThrow_WhenKeyLengthOrIvLengthOrPaddingIsInvalid()
    {
        var (key, iv) = AES256Cryptor.Generate();
        var shortBase64 = Convert.ToBase64String([1, 2, 3, 4]);

        var badKeyCryptor = new AES256Cryptor(shortBase64, iv);
        Should.Throw<ArgumentException>(() => badKeyCryptor.Encrypt("hello"));

        var badIvCryptor = new AES256Cryptor(key, shortBase64);
        Should.Throw<ArgumentException>(() => badIvCryptor.Encrypt("hello"));

        var validCryptor = new AES256Cryptor(key, iv);
        Should.Throw<CryptographicException>(() => validCryptor.Decrypt(shortBase64));

        string invalidPaddingCipherText;
        using (var aes = Aes.Create())
        {
            aes.Padding = PaddingMode.None;
            using var encryptor = aes.CreateEncryptor(Convert.FromBase64String(key), Convert.FromBase64String(iv));
            using var memoryStream = new MemoryStream();
            using (var cryptoStream = new CryptoStream(memoryStream, encryptor, CryptoStreamMode.Write))
            {
                cryptoStream.Write(new byte[16], 0, 16);
                cryptoStream.FlushFinalBlock();
            }

            invalidPaddingCipherText = Convert.ToBase64String(memoryStream.ToArray());
        }

        Should.Throw<CryptographicException>(() => validCryptor.Decrypt(invalidPaddingCipherText));
    }
}
