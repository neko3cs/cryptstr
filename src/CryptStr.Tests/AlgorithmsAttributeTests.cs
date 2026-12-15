using System.ComponentModel.DataAnnotations;

using Shouldly;

namespace CryptStr.Tests;

public class AlgorithmsAttributeTests
{
    public class アルゴリズム名のバリデーションを行う
    {
        [Theory]
        [InlineData(nameof(SupportAlgorithms.DES))]
        [InlineData(nameof(SupportAlgorithms.TripleDES))]
        [InlineData(nameof(SupportAlgorithms.AES256))]
        public void 対応アルゴリズム名を指定すると検証に成功する(string value)
        {
            var attribute = new AlgorithmsAttribute();

            var result = attribute.GetValidationResult(value, new ValidationContext(new object()));

            result.ShouldBe(ValidationResult.Success);
        }

        [Theory]
        [InlineData("AES")]
        [InlineData("aes256")]
        [InlineData("tripledes")]
        [InlineData("des")]
        [InlineData("")]
        public void 大文字小文字が異なる名前や空文字など未対応の名前を指定すると対応一覧付きで検証に失敗する(string value)
        {
            var attribute = new AlgorithmsAttribute();

            var result = attribute.GetValidationResult(value, new ValidationContext(new object()));

            result.ShouldNotBe(ValidationResult.Success);
            result.ShouldNotBeNull();
            result.ErrorMessage.ShouldNotBeNull();
            result.ErrorMessage.ShouldContain("Specified algorithms is not support.");
            result.ErrorMessage.ShouldContain("TripleDES");
            result.ErrorMessage.ShouldContain("DES");
            result.ErrorMessage.ShouldContain(nameof(SupportAlgorithms.AES256));
        }

        [Theory]
        [InlineData(null)]
        [InlineData(123)]
        public void 文字列以外の値を指定すると検証に失敗する(object value)
        {
            var attribute = new AlgorithmsAttribute();

            var result = attribute.GetValidationResult(value, new ValidationContext(new object()));

            result.ShouldNotBe(ValidationResult.Success);
            result.ShouldNotBeNull();
        }
    }
}
