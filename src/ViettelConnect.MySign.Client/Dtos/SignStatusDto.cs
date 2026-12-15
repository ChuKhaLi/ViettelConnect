namespace ViettelConnect.MySign.Client.Dtos;

/// <summary>Trạng thái một giao dịch ký, từ một lần hỏi <see cref="IViettelMySignClient.GetSignStatusAsync"/>.</summary>
public enum SignTransactionStatus
{
    /// <summary>Người ký chưa xác nhận; hỏi lại sau (Viettel hết hạn yêu cầu sau khoảng 2 phút).</summary>
    Pending,

    /// <summary>Người ký đã xác nhận; có chữ ký.</summary>
    Succeeded,

    /// <summary>Người ký từ chối.</summary>
    Rejected,

    /// <summary>Hết hạn chờ người ký xác nhận.</summary>
    TimedOut,

    /// <summary>Ký thất bại vì lý do khác (xem <see cref="SignStatusDto.FailureReason"/>).</summary>
    Failed,
}

/// <summary>Lý do khi giao dịch ký ở trạng thái <see cref="SignTransactionStatus.Failed"/>.</summary>
public enum SignFailureReason
{
    /// <summary>Ký lỗi phía Viettel/người ký (không thuộc các lý do dưới).</summary>
    SignFailed,

    /// <summary>Tài khoản không đủ số dư / lượt ký.</summary>
    InsufficientQuota,

    /// <summary>Chứng thư số hết hạn, bị thu hồi hoặc không hợp lệ.</summary>
    CertificateInvalid,
}

/// <summary>Kết quả một lần hỏi trạng thái giao dịch ký.</summary>
/// <param name="Status">Trạng thái đã phân loại. Pending/Succeeded/Rejected/TimedOut/Failed đều được trả về, không ném.</param>
/// <param name="Signatures">Chữ ký thô theo đúng thứ tự DocumentId đã truyền; rỗng trừ khi <paramref name="Status"/> là Succeeded.</param>
/// <param name="FailureReason">Lý do khi <paramref name="Status"/> là Failed (vd hết lượt ký, chứng thư không hợp lệ); null nếu khác.</param>
/// <param name="RawStatus">Mã trạng thái gốc của Viettel (để chẩn đoán).</param>
public sealed record SignStatusDto(
    SignTransactionStatus Status,
    IReadOnlyList<DocumentSignatureDto> Signatures,
    SignFailureReason? FailureReason,
    string? RawStatus)
{
    public override string ToString() =>
        $"SignStatusDto {{ Status = {Status}, Signatures = {Signatures.Count}, FailureReason = {FailureReason} }}";
}
