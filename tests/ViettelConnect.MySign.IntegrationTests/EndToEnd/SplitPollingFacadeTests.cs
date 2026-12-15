using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using ViettelConnect.MySign.Application.Abstractions;
using ViettelConnect.MySign.Client;
using ViettelConnect.MySign.Client.DependencyInjection;
using ViettelConnect.MySign.Client.Dtos;
using ViettelConnect.MySign.Domain.Errors;
using ViettelConnect.MySign.Domain.Signing;
using ViettelConnect.MySign.Infrastructure.Configuration;
using ViettelConnect.MySign.IntegrationTests.Fake;
using Xunit;

namespace ViettelConnect.MySign.IntegrationTests.EndToEnd;

/// <summary>
/// Kiểu hỏi trạng thái tách đôi: <c>SubmitSignHashesAsync</c> gửi yêu cầu rồi trả ngay mã giao dịch,
/// <c>GetSignStatusAsync</c> hỏi đúng một lần. Hai lời gọi có thể nằm ở hai request / hai scope khác nhau.
/// </summary>
public class SplitPollingFacadeTests
{
    private static ServiceProvider Build(FakeMySignServer fake, Action<MySignOptions>? extra = null)
    {
        var collection = new ServiceCollection();
        collection.AddViettelMySign(o =>
        {
            o.BaseUrl = fake.BaseUrl;
            o.ClientId = "client-A";
            o.ClientSecret = "secret-A";
            o.ProfileId = "profile-1";
            o.UserId = "user-1";
            extra?.Invoke(o);
        });
        return collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private static HashDocumentDto Doc(string id) =>
        new(id, "Biên bản thí nghiệm", SHA256.HashData(Encoding.UTF8.GetBytes(id)));

    private static byte[] ExpectedSignature(HashDocumentDto doc) =>
        FakeMySignServer.SignatureFor(Convert.ToBase64String(doc.Sha256));

    private static async Task<T> InScope<T>(ServiceProvider sp, Func<IViettelMySignClient, Task<T>> action)
    {
        await using var scope = sp.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<IViettelMySignClient>());
    }

    [Theory]
    [InlineData(SignMode.Polling)]
    [InlineData(SignMode.Synchronous)]
    public async Task Submit_sends_one_async_signHash_and_returns_transaction_and_certificate(SignMode mode)
    {
        await using var fake = await FakeMySignServer.StartAsync();
        await using var sp = Build(fake, o => o.SignMode = mode);

        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a"), Doc("b")], "Ký")));

        Assert.Equal("tx-1", submitted.TransactionId);
        Assert.Equal("cred-001", submitted.Certificate.CredentialId);
        Assert.Equal(new byte[] { 1, 2, 3 }, submitted.Certificate.Chain[0]);
        using (var sent = Assert.Single(fake.RequestsFor("signHash")).Json())
        {
            Assert.Equal(2, sent.RootElement.GetProperty("async").GetInt32());
        }

        Assert.Empty(fake.RequestsFor("requests/status"));
    }

    [Fact]
    public async Task Submit_without_transaction_id_is_a_protocol_violation()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.OmitTransactionId = true;
        await using var sp = Build(fake);

        var ex = await Assert.ThrowsAsync<MySignException>(
            () => InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")]))));

        Assert.Equal(MySignErrorCategory.ProtocolViolation, ex.Category);
    }

    [Fact]
    public async Task Status_while_pending_makes_exactly_one_call_and_returns_no_signatures()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = ["4000"];
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")])));

        var status = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"]));

        Assert.Equal(SignTransactionStatus.Pending, status.Status);
        Assert.Empty(status.Signatures);
        Assert.Null(status.FailureReason);
        Assert.Single(fake.RequestsFor("requests/status"));
    }

    [Fact]
    public async Task Status_when_signed_maps_signatures_to_document_ids_in_submit_order_across_scopes()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = ["4000", "1"];
        await using var sp = Build(fake);
        var docs = new[] { Doc("b-2"), Doc("a-1") };
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto(docs)));

        var first = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["b-2", "a-1"]));
        var second = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["b-2", "a-1"]));

        Assert.Equal(SignTransactionStatus.Pending, first.Status);
        Assert.Equal(SignTransactionStatus.Succeeded, second.Status);
        Assert.Equal(["b-2", "a-1"], second.Signatures.Select(s => s.DocumentId));
        Assert.Equal(ExpectedSignature(docs[0]), second.Signatures[0].Signature);
        Assert.Equal(ExpectedSignature(docs[1]), second.Signatures[1].Signature);
        Assert.Equal(1, fake.LoginCount); // token dùng lại giữa các scope (các request khác nhau)
    }

    [Theory]
    [InlineData("4002", SignTransactionStatus.Rejected, null)]
    [InlineData("4001", SignTransactionStatus.TimedOut, null)]
    [InlineData("4004", SignTransactionStatus.Failed, SignFailureReason.SignFailed)]
    [InlineData("4005", SignTransactionStatus.Failed, SignFailureReason.InsufficientQuota)]
    [InlineData("13003", SignTransactionStatus.Failed, SignFailureReason.CertificateInvalid)]
    public async Task Final_statuses_are_returned_not_thrown(string raw, SignTransactionStatus expected, SignFailureReason? reason)
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = [raw];
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")])));

        var status = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"]));

        Assert.Equal(expected, status.Status);
        Assert.Equal(reason, status.FailureReason);
        Assert.Equal(raw, status.RawStatus);
        Assert.Empty(status.Signatures);
    }

    [Fact]
    public async Task Signature_count_mismatch_is_a_protocol_violation_carrying_the_transaction_id()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = ["1"];
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a"), Doc("b")])));

        // Người gọi truyền lại sai số tài liệu so với lúc Submit.
        var ex = await Assert.ThrowsAsync<MySignException>(
            () => InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"])));

        Assert.Equal(MySignErrorCategory.ProtocolViolation, ex.Category);
        Assert.Equal("tx-1", ex.TransactionId);
    }

    [Fact]
    public async Task Viettel_error_on_status_is_thrown_with_the_transaction_id()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")])));
        fake.Scenario.ErrorByRoute["requests/status"] = (400, "{\"error\":\"58092\",\"error_description\":\"transaction is expired\"}");

        var ex = await Assert.ThrowsAsync<MySignException>(
            () => InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"])));

        Assert.Equal("58092", ex.RawCode);
        Assert.Equal("tx-1", ex.TransactionId);
    }

    [Theory]
    [InlineData("9999")]
    [InlineData("")]
    public async Task Unknown_or_empty_status_is_pending(string raw)
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = [raw];
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")])));

        var status = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"]));

        Assert.Equal(SignTransactionStatus.Pending, status.Status);
        Assert.Empty(status.Signatures);
    }

    [Fact]
    public async Task Network_failure_on_status_is_thrown_as_transport_with_the_transaction_id_not_pending()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        await using var sp = Build(fake);
        var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([Doc("a")])));
        fake.Scenario.ErrorByRoute["requests/status"] = (503, string.Empty);

        var ex = await Assert.ThrowsAsync<MySignException>(
            () => InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, ["a"])));

        Assert.Equal(MySignErrorCategory.Transport, ex.Category);
        Assert.Equal("tx-1", ex.TransactionId);
    }

    private sealed class LabCredentials : IMySignCredentialsAccessor
    {
        private static readonly AsyncLocal<string?> CurrentLab = new();

        public static string? Lab
        {
            get => CurrentLab.Value;
            set => CurrentLab.Value = value;
        }

        public MySignCredentials Get()
        {
            var lab = Lab ?? throw new InvalidOperationException("no lab");
            return new("client-" + lab, "secret-" + lab, "profile-1", "user-" + lab);
        }
    }

    [Fact]
    public async Task Two_labs_in_parallel_use_their_own_credentials_for_submit_and_status()
    {
        await using var fake = await FakeMySignServer.StartAsync();
        fake.Scenario.StatusSequence["tx-1"] = ["1"];
        fake.Scenario.StatusSequence["tx-2"] = ["1"];
        var collection = new ServiceCollection();
        collection.AddViettelMySign(o =>
        {
            o.BaseUrl = fake.BaseUrl;
            o.CredentialsMode = CredentialsMode.Dynamic;
        });
        collection.AddSingleton<IMySignCredentialsAccessor, LabCredentials>();
        await using var sp = collection.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        async Task<(HashDocumentDto Doc, SignStatusDto Status)> SignAs(string lab) => await Task.Run(async () =>
        {
            LabCredentials.Lab = lab;
            var doc = Doc("doc-" + lab);
            var submitted = await InScope(sp, c => c.SubmitSignHashesAsync(new SignHashesRequestDto([doc])));
            var status = await InScope(sp, c => c.GetSignStatusAsync(submitted.TransactionId, [doc.DocumentId]));
            return (doc, status);
        });

        var results = await Task.WhenAll(SignAs("A"), SignAs("B"));

        foreach (var (doc, status) in results)
        {
            Assert.Equal(SignTransactionStatus.Succeeded, status.Status);
            Assert.Equal(ExpectedSignature(doc), Assert.Single(status.Signatures).Signature);
        }

        var loginClients = fake.RequestsFor("ras/v1/login")
            .Select(r =>
            {
                using var json = r.Json();
                return json.RootElement.GetProperty("client_id").GetString()!;
            })
            .Order()
            .ToArray();
        Assert.Equal(["client-A", "client-B"], loginClients);
    }

    public static TheoryData<string, string[]> InvalidStatusArguments => new()
    {
        { " ", ["a"] },
        { "tx-1", [] },
        { "tx-1", ["a", "a"] },
        { "tx-1", ["a", " "] },
    };

    [Theory]
    [MemberData(nameof(InvalidStatusArguments))]
    public async Task Invalid_status_arguments_fail_validation_without_network(string transactionId, string[] documentIds)
    {
        await using var fake = await FakeMySignServer.StartAsync();
        await using var sp = Build(fake);

        var ex = await Assert.ThrowsAsync<MySignException>(
            () => InScope(sp, c => c.GetSignStatusAsync(transactionId, documentIds)));

        Assert.Equal(MySignErrorCategory.Validation, ex.Category);
        Assert.Empty(fake.Requests);
    }
}
