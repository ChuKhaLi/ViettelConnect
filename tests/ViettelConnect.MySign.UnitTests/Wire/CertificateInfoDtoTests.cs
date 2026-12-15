using System.Text.Json;
using ViettelConnect.MySign.Infrastructure.Wire;
using Xunit;

namespace ViettelConnect.MySign.UnitTests.Wire;

public class CertificateInfoDtoTests
{
    // Tài liệu v1.8 viết "SerialNumber" trong ví dụ, "cert/serialNumber" trong bảng; MySign thật (15/12/2026) trả "serialNumber".
    [Theory]
    [InlineData("SerialNumber")]
    [InlineData("serialNumber")]
    public void Serial_number_is_read_with_either_casing(string fieldName)
    {
        var json = "[{\"credential_id\":\"c1\",\"cert\":{\"" + fieldName + "\":\"5AAC41CD8FA22B953640\"}}]";

        var dtos = JsonSerializer.Deserialize<List<CertificateInfoDto>>(json, MySignJsonOptions.Wire);

        var dto = Assert.Single(dtos!);
        Assert.Equal("5AAC41CD8FA22B953640", dto.Cert?.SerialNumber);
    }
}
