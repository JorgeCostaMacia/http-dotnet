using JorgeCostaMacia.Http.Serilog.Infrastructure.Helpers;

namespace JorgeCostaMacia.Http.Serilog.Tests.Infrastructure.Helpers;

public sealed class SensitiveDataMaskerTests
{
    [Theory]
    [InlineData("password")]
    [InlineData("Password")]
    [InlineData("clientSecret")]
    [InlineData("client_secret")]
    [InlineData("access_token")]
    [InlineData("refreshToken")]
    [InlineData("X-Api-Key")]
    [InlineData("apiKey")]
    [InlineData("Authorization")]
    [InlineData("credentials")]
    [InlineData("pwd")]
    public void IsSensitive_WithASecretName_ReturnsTrue(string name)
        => Assert.True(SensitiveDataMasker.IsSensitive(name));

    [Theory]
    [InlineData("name")]
    [InlineData("email")]
    [InlineData("patientId")]
    [InlineData("key")]
    public void IsSensitive_WithAnOrdinaryName_ReturnsFalse(string name)
        => Assert.False(SensitiveDataMasker.IsSensitive(name));

    [Theory]
    [InlineData("{\"user\":\"ana\",\"password\":\"hunter2\"}", "{\"user\":\"ana\",\"password\":\"***\"}")]
    [InlineData("{ \"password\" : \"a \\\"quoted\\\" one\", \"b\": 1 }", "{ \"password\" : \"***\", \"b\": 1 }")]
    [InlineData("{\"pin\":1,\"apiKey\":12345}", "{\"pin\":1,\"apiKey\":\"***\"}")]
    [InlineData(
        "{\"auth\":{\"clientSecret\":\"s\",\"scope\":\"x\"}}",
        "{\"auth\":{\"clientSecret\":\"***\",\"scope\":\"x\"}}")]
    [InlineData("[{\"token\":\"a\"},{\"token\":\"b\"}]", "[{\"token\":\"***\"},{\"token\":\"***\"}]")]
    [InlineData("{\"credentials\":{\"user\":\"u\",\"pass\":[1,2]},\"n\":2}", "{\"credentials\":\"***\",\"n\":2}")]
    [InlineData("{\"token\":null}", "{\"token\":\"***\"}")]
    public void MaskJson_WithSecretFields_HidesOnlyTheirValues(string json, string expected)
        => Assert.Equal(expected, SensitiveDataMasker.MaskJson(json));

    [Fact]
    public void MaskJson_WithASecretNameInsideAValue_KeepsTheValue()
    {
        string json = "{\"note\":\"the \\\"password\\\": is not here\",\"tags\":[\"token\",\":\"]}";

        Assert.Equal(json, SensitiveDataMasker.MaskJson(json));
    }

    [Theory]
    [InlineData("{\"user\":\"ana\",\"password\":\"hun", "{\"user\":\"ana\",\"password\":\"***\"")]
    [InlineData("{\"user\":\"ana\",\"password\":", "{\"user\":\"ana\",\"password\":")]
    [InlineData("{\"user\":\"an", "{\"user\":\"an")]
    public void MaskJson_WithATextCutAtTheLimit_HidesWhatItCanAndKeepsTheRest(string json, string expected)
        => Assert.Equal(expected, SensitiveDataMasker.MaskJson(json));

    // System.Text.Json binds "password" as "password", so the log must hide its value too.
    [Theory]
    [InlineData("{\"p\\u0061ssword\":\"hunter2\"}", "{\"p\\u0061ssword\":\"***\"}")]
    [InlineData("{\"api\\u005Fkey\":\"abc\",\"a\\\"b\":1}", "{\"api\\u005Fkey\":\"***\",\"a\\\"b\":1}")]
    [InlineData("{\"bad\\uZZZZ\":1}", "{\"bad\\uZZZZ\":1}")]
    public void MaskJson_WithAnEscapedFieldName_ReadsTheNameWithItsEscapesResolved(string json, string expected)
        => Assert.Equal(expected, SensitiveDataMasker.MaskJson(json));

    [Fact]
    public void MaskJson_WithTextThatIsNotJson_KeepsIt()
        => Assert.Equal("not json at all", SensitiveDataMasker.MaskJson("not json at all"));

    [Theory]
    [InlineData("?page=2&access_token=abc", "?page=2&access_token=***")]
    [InlineData("user=ana&password=hunter2", "user=ana&password=***")]
    [InlineData("?api%5Fkey=abc&q=a+b", "?api%5Fkey=***&q=a+b")]
    [InlineData("?token", "?token")]
    [InlineData("?a=1&&b=2", "?a=1&&b=2")]
    [InlineData("", "")]
    public void MaskForm_WithSecretFields_HidesOnlyTheirValues(string text, string expected)
        => Assert.Equal(expected, SensitiveDataMasker.MaskForm(text));
}
