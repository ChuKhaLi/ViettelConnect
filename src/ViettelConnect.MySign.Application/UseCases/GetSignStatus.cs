using ViettelConnect.MySign.Application.Abstractions;
using ViettelConnect.MySign.Domain.Errors;
using ViettelConnect.MySign.Domain.Signing;

namespace ViettelConnect.MySign.Application.UseCases;

/// <summary>
/// Kết quả một lần hỏi trạng thái giao dịch ký. <see cref="Signatures"/> chỉ có khi <see cref="Status"/> là Succeeded;
/// <see cref="FailureCategory"/> chỉ có khi là Failed.
/// </summary>
internal sealed record SignStatusResult(
    SignStatus Status,
    IReadOnlyList<DocumentSignature> Signatures,
    MySignErrorCategory? FailureCategory,
    string? RawStatus);

/// <summary>
/// Nửa sau của kiểu hỏi trạng thái tách đôi: hỏi <c>requests/status</c> đúng một lần, không chờ, không giữ trạng thái.
/// Chữ ký được ghép theo vị trí với <c>documentIds</c> (đúng thứ tự lúc Submit). Kết cục cuối (từ chối, hết hạn, thất bại)
/// được trả về; lỗi của chính lời gọi (mạng, xác thực, mã Viettel như giao dịch hết hạn/không tồn tại) được ném kèm mã giao dịch.
/// </summary>
internal sealed class GetSignStatus
{
    private readonly IMySignWireClient _wire;
    private readonly IMySignCredentialsAccessor _credentials;
    private readonly ICorrelationIdAccessor _correlation;

    public GetSignStatus(IMySignWireClient wire, IMySignCredentialsAccessor credentials, ICorrelationIdAccessor correlation)
    {
        _wire = wire ?? throw new ArgumentNullException(nameof(wire));
        _credentials = credentials ?? throw new ArgumentNullException(nameof(credentials));
        _correlation = correlation ?? throw new ArgumentNullException(nameof(correlation));
    }

    public async Task<SignStatusResult> ExecuteAsync(string transactionId, IReadOnlyList<string> documentIds, CancellationToken ct)
    {
        Validate(transactionId, documentIds);

        StatusSnapshot snapshot;
        try
        {
            snapshot = await _wire.GetStatusAsync(_credentials.Get(), transactionId, ct).ConfigureAwait(false);
        }
        catch (MySignException ex) when (ex.TransactionId is null)
        {
            throw ex is MySignTimeoutException
                ? new MySignTimeoutException(ex.Detail, ex.CorrelationId, transactionId, ex.RawCode, ex)
                : new MySignException(ex.Category, ex.RawCode, ex.Detail, ex.CorrelationId, ex, transactionId);
        }

        switch (snapshot.Status)
        {
            case SignStatus.Succeeded:
                if (snapshot.Signatures.Count != documentIds.Count)
                {
                    // Không bao giờ trả kết quả thiếu hoặc lệch thứ tự.
                    throw new MySignException(
                        MySignErrorCategory.ProtocolViolation,
                        rawCode: null,
                        $"MySign trả {snapshot.Signatures.Count} chữ ký cho {documentIds.Count} tài liệu.",
                        _correlation.Current,
                        transactionId: transactionId);
                }

                var signatures = new DocumentSignature[documentIds.Count];
                for (var i = 0; i < signatures.Length; i++)
                {
                    signatures[i] = new DocumentSignature(documentIds[i], snapshot.Signatures[i]);
                }

                return new SignStatusResult(SignStatus.Succeeded, signatures, null, snapshot.RawStatus);

            case SignStatus.Failed:
                return new SignStatusResult(SignStatus.Failed, [], SignHashesSupport.FailedCategory(snapshot.RawStatus), snapshot.RawStatus);

            case SignStatus.Rejected:
            case SignStatus.TimedOut:
                return new SignStatusResult(snapshot.Status, [], null, snapshot.RawStatus);

            case SignStatus.Pending:
            default:
                // Trạng thái lạ được coi là còn chờ (như PollSignStatus).
                return new SignStatusResult(SignStatus.Pending, [], null, snapshot.RawStatus);
        }
    }

    private void Validate(string transactionId, IReadOnlyList<string> documentIds)
    {
        if (string.IsNullOrWhiteSpace(transactionId))
        {
            throw SignHashesSupport.Fail(_correlation, MySignErrorCategory.Validation, "Thiếu mã giao dịch (transactionId).");
        }

        if (documentIds is null || documentIds.Count == 0)
        {
            throw SignHashesSupport.Fail(_correlation, MySignErrorCategory.Validation, "Thiếu danh sách DocumentId (đúng thứ tự lúc gửi ký).");
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < documentIds.Count; i++)
        {
            if (string.IsNullOrWhiteSpace(documentIds[i]))
            {
                throw SignHashesSupport.Fail(_correlation, MySignErrorCategory.Validation, $"DocumentId thứ {i + 1} bị trống.");
            }

            if (!seen.Add(documentIds[i]))
            {
                throw SignHashesSupport.Fail(_correlation, MySignErrorCategory.Validation, $"DocumentId thứ {i + 1} bị trùng.");
            }
        }
    }
}
