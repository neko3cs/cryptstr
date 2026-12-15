using System;

using Shouldly;

namespace CryptStr.Tests;

public class AlgorithmRegistryTests
{
    public class 対応アルゴリズムから暗号プロバイダーを生成する
    {
        [Theory]
        [InlineData(nameof(SupportAlgorithms.DES), typeof(DESCryptor))]
        [InlineData(nameof(SupportAlgorithms.TripleDES), typeof(TripleDESCryptor))]
        [InlineData(nameof(SupportAlgorithms.AES256), typeof(AES256Cryptor))]
        public void 対応アルゴリズム名を指定すると対応する暗号プロバイダーの型を返す(string algorithm, Type expectedType)
        {
            var (key, iv) = AlgorithmRegistry.GenerateKeyAndIV(algorithm);

            var cryptor = AlgorithmRegistry.CreateCryptor(key, iv, algorithm);

            cryptor.ShouldBeOfType(expectedType);
        }
    }

    public class 未対応アルゴリズムで鍵生成を拒否する
    {
        [Theory]
        [InlineData("Unsupported")]
        [InlineData("")]
        public void 未対応の名前や空文字列を指定するとArgumentExceptionを送出する(string algorithm)
        {
            var exception = Should.Throw<ArgumentException>(() => AlgorithmRegistry.GenerateKeyAndIV(algorithm));

            exception.ParamName.ShouldBe("algorithm");
            exception.Message.ShouldContain("Unsupported algorithms.");
        }
    }
}
