using ViettelConnect.MySign.Domain.Errors;
using Xunit;

namespace ViettelConnect.MySign.UnitTests.Domain;

public sealed class MySignErrorCatalogTests
{
    [Theory]
    [InlineData("59033", MySignErrorCategory.Authentication)]
    [InlineData("59009", MySignErrorCategory.Authentication)]
    [InlineData("86024", MySignErrorCategory.Authentication)]
    [InlineData("58008", MySignErrorCategory.Authentication)]
    [InlineData("58058", MySignErrorCategory.Validation)]
    [InlineData("invalid_request", MySignErrorCategory.Validation)]
    [InlineData("4001", MySignErrorCategory.SignTimeout)]
    [InlineData("4002", MySignErrorCategory.SignRejected)]
    [InlineData("4005", MySignErrorCategory.InsufficientQuota)]
    [InlineData(" INVALID_REQUEST ", MySignErrorCategory.Validation)]
    [InlineData("zzz", MySignErrorCategory.Unknown)]
    [InlineData(null, MySignErrorCategory.Unknown)]
    public void Classify_maps_code(string? code, MySignErrorCategory expected)
        => Assert.Equal(expected, MySignErrorCatalog.Classify(code));

    [Fact]
    public void Hint_explains_unknown_user_id_without_any_identifier()
    {
        var hint = MySignErrorCatalog.Hint("59009");

        Assert.NotNull(hint);
        Assert.Contains("user_id", hint);
    }

    [Theory]
    [InlineData("59033")]
    [InlineData("zzz")]
    [InlineData(null)]
    public void Hint_is_null_for_codes_without_one(string? code) => Assert.Null(MySignErrorCatalog.Hint(code));
}
