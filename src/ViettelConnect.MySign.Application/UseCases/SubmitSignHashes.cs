using ViettelConnect.MySign.Application.Abstractions;
using ViettelConnect.MySign.Domain.Errors;

namespace ViettelConnect.MySign.Application.UseCases;

/// <summary>
/// Nửa đầu của kiểu hỏi trạng thái tách đôi: gửi signHash bất đồng bộ (mã hỏi trạng thái) rồi trả ngay mã giao dịch
/// và chứng thư đã chọn, không chờ người ký. Không giữ trạng thái: người gọi lưu mã giao dịch và danh sách
/// DocumentId theo thứ tự để hỏi bằng <see cref="GetSignStatus"/>. signHash không được tự thử lại (xem WireClient).
/// </summary>
internal sealed class SubmitSignHashes
{
    private readonly IMySignWireClient _wire;
    private readonly IMySignCredentialsAccessor _credentials;
    private readonly ICertificateSelector _selector;
    private readonly ISignAuthorizationProvider _authorization;
    private readonly ICorrelationIdAccessor _correlation;
    private readonly MySignSigningSettings _settings;

    public SubmitSignHashes(
        IMySignWireClient wire,
        IMySignCredentialsAccessor credentials,
        ICertificateSelector selector,
        ISignAuthorizationProvider authorization,
        ICorrelationIdAccessor correlation,
        MySignSigningSettings settings)
    {
        _wire = wire ?? throw new ArgumentNullException(nameof(wire));
        _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
        _selector = selector ?? throw new ArgumentNullException(nameof(selector));
        _authorization = authorization ?? throw new ArgumentNullException(nameof(authorization));
        _correlation = correlation ?? throw new ArgumentNullException(nameof(correlation));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public async Task<BeginSignResult> ExecuteAsync(SignHashesRequest request, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(request);
        SignHashesSupport.Validate(request, _correlation);

        var who = _credentials.Get();
        var certificate = await SignHashesSupport
            .SelectCertificateAsync(_wire, who, request.CredentialId, _selector, _correlation, ct).ConfigureAwait(false);
        var sad = await _authorization.GetSadAsync(who, certificate, ct).ConfigureAwait(false);

        // Luôn là kiểu hỏi trạng thái, bất kể SignMode (SignMode chỉ áp cho SignHashesAsync).
        var wireRequest = SignHashesSupport.BuildWireRequest(request, certificate, _settings.PollingAsyncCode, sad);
        var response = await _wire.SignHashAsync(who, wireRequest, ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(response.TransactionId))
        {
            throw SignHashesSupport.Fail(
                _correlation, MySignErrorCategory.ProtocolViolation, "MySign không trả mã giao dịch cho yêu cầu ký bất đồng bộ.");
        }

        return new BeginSignResult(response.TransactionId, certificate);
    }
}
