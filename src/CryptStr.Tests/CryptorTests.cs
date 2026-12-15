using System;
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

    public class 平文を暗号化して同じパラメーターで元の文字列へ復号する
    {
        [Theory]
        [MemberData(nameof(PlainTextValues), MemberType = typeof(CryptorTests))]
        public void DESでさまざまな平文を往復変換できる(string value)
        {
            var (key, iv) = DESCryptor.Generate();
            var cryptor = new DESCryptor(key, iv);

            var encrypted = cryptor.Encrypt(value);
            var decrypted = cryptor.Decrypt(encrypted);

            encrypted.ShouldNotBeNullOrEmpty();
            decrypted.ShouldBe(value);
        }

        [Theory]
        [MemberData(nameof(PlainTextValues), MemberType = typeof(CryptorTests))]
        public void TripleDESでさまざまな平文を往復変換できる(string value)
        {
            var (key, iv) = TripleDESCryptor.Generate();
            var cryptor = new TripleDESCryptor(key, iv);

            var encrypted = cryptor.Encrypt(value);
            var decrypted = cryptor.Decrypt(encrypted);

            encrypted.ShouldNotBeNullOrEmpty();
            decrypted.ShouldBe(value);
        }

        [Theory]
        [MemberData(nameof(PlainTextValues), MemberType = typeof(CryptorTests))]
        public void AES256でさまざまな平文を往復変換できる(string value)
        {
            var (key, iv) = AES256Cryptor.Generate();
            var cryptor = new AES256Cryptor(key, iv);

            var encrypted = cryptor.Encrypt(value);
            var decrypted = cryptor.Decrypt(encrypted);

            encrypted.ShouldNotBeNullOrEmpty();
            decrypted.ShouldBe(value);
        }

        [Theory]
        [InlineData(nameof(SupportAlgorithms.AES256))]
        [InlineData(nameof(SupportAlgorithms.TripleDES))]
        [InlineData(nameof(SupportAlgorithms.DES))]
        public void 空文字列の暗号文を復号すると空文字列を返す(string algorithm)
        {
            var (key, iv) = AlgorithmRegistry.GenerateKeyAndIV(algorithm);
            var cryptor = AlgorithmRegistry.CreateCryptor(key, iv, algorithm);

            cryptor.Decrypt(string.Empty).ShouldBe(string.Empty);
        }

        [Fact]
        public void 先頭にUTF8のBOMを含む平文は復号時に先頭BOMが取り除かれる()
        {
            var (key, iv) = AES256Cryptor.Generate();
            var cryptor = new AES256Cryptor(key, iv);

            var encrypted = cryptor.Encrypt("\uFEFFhello");

            cryptor.Decrypt(encrypted).ShouldBe("hello");
        }

        [Fact]
        public void UTF8としてデコードできないバイト列は復号時に置換文字へ変換される()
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
        public void 鍵とIVと暗号文のBase64に含まれる空白や改行を受け付ける()
        {
            var (key, iv) = AES256Cryptor.Generate();
            var keyWithWhitespace = $" {key[..8]}\t{key[8..16]}\r\n{key[16..]} ";
            var ivWithWhitespace = $"\n{iv[..8]} {iv[8..]}\t";

            var cryptor = new AES256Cryptor(keyWithWhitespace, ivWithWhitespace);
            var encrypted = cryptor.Encrypt("hello world");
            var cipherWithWhitespace = $"{encrypted[..8]} \t\r\n{encrypted[8..]}";

            cryptor.Decrypt(cipherWithWhitespace).ShouldBe("hello world");
        }
    }

    public class アルゴリズムごとに仕様どおりの鍵長とIV長を生成および受け入れる
    {
        [Fact]
        public void DESは8バイトの鍵と8バイトのIVを生成する()
        {
            var (key, iv) = DESCryptor.Generate();

            Convert.FromBase64String(key).Length.ShouldBe(8);
            Convert.FromBase64String(iv).Length.ShouldBe(8);
        }

        [Fact]
        public void TripleDESは24バイトの鍵と8バイトのIVを生成する()
        {
            var (key, iv) = TripleDESCryptor.Generate();

            Convert.FromBase64String(key).Length.ShouldBe(24);
            Convert.FromBase64String(iv).Length.ShouldBe(8);
        }

        [Fact]
        public void AES256は32バイトの鍵と16バイトのIVを生成する()
        {
            var (key, iv) = AES256Cryptor.Generate();

            Convert.FromBase64String(key).Length.ShouldBe(32);
            Convert.FromBase64String(iv).Length.ShouldBe(16);
        }

        [Theory]
        [InlineData(16)]
        [InlineData(24)]
        public void AES256は16バイトと24バイトの鍵も受け入れて往復変換できる(int keyByteLength)
        {
            var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(keyByteLength));
            var iv = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
            var cryptor = new AES256Cryptor(key, iv);

            var encrypted = cryptor.Encrypt("hello aes");

            cryptor.Decrypt(encrypted).ShouldBe("hello aes");
        }

        [Fact]
        public void TripleDESは16バイトの鍵も受け入れて往復変換できる()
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
    }

    public class 不正なBase64や暗号パラメーターを拒否する
    {
        [Fact]
        public void 鍵またはIVが不正なBase64の場合はFormatExceptionを送出する()
        {
            var (key, iv) = AES256Cryptor.Generate();

            Should.Throw<FormatException>(() => new AES256Cryptor("not-base64!!!", iv));
            Should.Throw<FormatException>(() => new AES256Cryptor(key, "not-base64!!!"));
        }

        [Fact]
        public void 暗号文が不正なBase64の場合はFormatExceptionを送出する()
        {
            var (key, iv) = AES256Cryptor.Generate();
            var cryptor = new AES256Cryptor(key, iv);

            Should.Throw<FormatException>(() => cryptor.Decrypt("not-base64!!!"));
        }

        [Fact]
        public void 鍵長やIV長やブロック長やパディングが不正な場合は例外を送出する()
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
}
