using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using ViettelConnect.MySign.Client;
using ViettelConnect.MySign.Client.DependencyInjection;
using ViettelConnect.MySign.Client.Dtos;
using ViettelConnect.MySign.Domain.Signing;
using Xunit;

namespace ViettelConnect.MySign.IntegrationTests.RealAccount;

/// <summary>
/// Kiểm tra khói với tài khoản MySign thật (người ký phải bấm xác nhận trên ứng dụng MySign). Chỉ chạy khi có đủ biến môi trường
/// <c>VIETTEL_MYSIGN_*</c>; tuỳ chọn <c>VIETTEL_MYSIGN_BASE_URL</c>. <c>VIETTEL_MYSIGN_USER_ID</c> là tên tài khoản MySign
/// của người ký (tài khoản cá nhân: số CCCD, không tiền tố). Đã chạy thành công với tài khoản thật ngày 15/12/2026.
/// </summary>
public class RealAccountSmokeTests
{
    [RealAccountFact]
    public Task List_certificates_and_sign_one_hash_verifies_against_chain_head() => SignOneHashAndVerify(SignMode.Polling);

    /// <summary>Kiểu đồng bộ (<c>async = 0</c>): một lời gọi <c>signHash</c> chờ tới khi người ký xác nhận.</summary>
    [RealAccountFact]
    public Task Synchronous_sign_one_hash_verifies_against_chain_head() => SignOneHashAndVerify(SignMode.Synchronous);

    /// <summary>Hỏi trạng thái tách đôi: Submit trả ngay, rồi GetSignStatus mỗi 3 giây (mỗi lần một lời gọi) tới khi có kết cục.</summary>
    [RealAccountFact]
    public async Task Split_submit_then_get_status_verifies_against_chain_head()
    {
        await using var provider = BuildProvider(SignMode.Polling);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"viettelconnect-smoke-{Guid.NewGuid():N}"));

        BeginSignResultDto submitted;
        await using (var scope = provider.CreateAsyncScope())
        {
            submitted = await scope.ServiceProvider.GetRequiredService<IViettelMySignClient>().SubmitSignHashesAsync(
                new SignHashesRequestDto([new HashDocumentDto("smoke-1", "ViettelConnect smoke test", hash)], "ViettelConnect smoke test (Split)"));
        }

        SignStatusDto status;
        var deadline = DateTimeOffset.UtcNow.AddMinutes(3);
        do
        {
            await Task.Delay(TimeSpan.FromSeconds(3));
            await using var scope = provider.CreateAsyncScope(); // mỗi lần hỏi như một request riêng
            status = await scope.ServiceProvider.GetRequiredService<IViettelMySignClient>()
                .GetSignStatusAsync(submitted.TransactionId, ["smoke-1"]);
        }
        while (status.Status == SignTransactionStatus.Pending && DateTimeOffset.UtcNow < deadline);

        Assert.Equal(SignTransactionStatus.Succeeded, status.Status);
        Verify(submitted.Certificate.Chain[0], hash, Assert.Single(status.Signatures).Signature);
    }

    private static ServiceProvider BuildProvider(SignMode mode)
    {
        var baseUrl = Environment.GetEnvironmentVariable("VIETTEL_MYSIGN_BASE_URL");
        var services = new ServiceCollection();
        services.AddViettelMySign(o =>
        {
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                o.BaseUrl = baseUrl;
            }

            o.ClientId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ClientIdVar)!;
            o.ClientSecret = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ClientSecretVar)!;
            o.ProfileId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ProfileIdVar)!;
            o.UserId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.UserIdVar)!;
            o.SignMode = mode;
        });
        return services.BuildServiceProvider();
    }

    private static void Verify(byte[] signerCertificate, byte[] hash, byte[] signature)
    {
        // signAlgo của SDK là rsaEncryption (PKCS#1 v1.5) trên SHA-256; chứng thư người ký đứng đầu chuỗi.
#if NET9_0_OR_GREATER
        using var signer = X509CertificateLoader.LoadCertificate(signerCertificate);
#else
        using var signer = new X509Certificate2(signerCertificate);
#endif
        using var rsa = signer.GetRSAPublicKey();
        Assert.NotNull(rsa);
        Assert.True(rsa.VerifyHash(hash, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }

    private static async Task SignOneHashAndVerify(SignMode mode)
    {
        var baseUrl = Environment.GetEnvironmentVariable("VIETTEL_MYSIGN_BASE_URL");

        var services = new ServiceCollection();
        services.AddViettelMySign(o =>
        {
            if (!string.IsNullOrWhiteSpace(baseUrl))
            {
                o.BaseUrl = baseUrl;
            }

            o.ClientId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ClientIdVar)!;
            o.ClientSecret = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ClientSecretVar)!;
            o.ProfileId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.ProfileIdVar)!;
            o.UserId = Environment.GetEnvironmentVariable(RealAccountFactAttribute.UserIdVar)!;
            o.SignMode = mode;
        });

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var client = scope.ServiceProvider.GetRequiredService<IViettelMySignClient>();

        var certificates = await client.ListCertificatesAsync();
        Assert.NotEmpty(certificates);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"viettelconnect-smoke-{Guid.NewGuid():N}"));
        var result = await client.SignHashesAsync(new SignHashesRequestDto(
            [new HashDocumentDto("smoke-1", "ViettelConnect smoke test", hash)],
            Description: $"ViettelConnect smoke test ({mode})"));

        var signature = Assert.Single(result.Signatures);
        Assert.NotEmpty(result.Certificate.Chain);

        // signAlgo của SDK là rsaEncryption (PKCS#1 v1.5) trên SHA-256; chứng thư người ký đứng đầu chuỗi.
#if NET9_0_OR_GREATER
        using var signer = X509CertificateLoader.LoadCertificate(result.Certificate.Chain[0]);
#else
        using var signer = new X509Certificate2(result.Certificate.Chain[0]);
#endif
        using var rsa = signer.GetRSAPublicKey();
        Assert.NotNull(rsa);
        Assert.True(rsa.VerifyHash(hash, signature.Signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1));
    }
}
