using ViettelConnect.MySign.Client.Dtos;
using ViettelConnect.MySign.Domain.Errors;

namespace ViettelConnect.MySign.Client;

/// <summary>
/// Facade công khai của SDK Viettel MySign: ký mã băm SHA-256, người ký xác nhận từng yêu cầu trên ứng dụng MySign.
/// Đăng ký bằng <c>services.AddViettelMySign(...)</c>; dịch vụ là scoped. Thông tin đăng nhập lấy theo từng lời gọi
/// (chế độ Static: từ options; Dynamic: từ <c>IMySignCredentialsAccessor</c> của ứng dụng).
/// </summary>
/// <remarks>
/// Lỗi nghiệp vụ/giao thức ném <see cref="MySignException"/>; hết thời gian chờ người ký luôn là
/// <see cref="MySignTimeoutException"/> ở mọi chế độ ký. Lỗi xảy ra sau khi Viettel đã nhận yêu cầu ký mang
/// <see cref="MySignException.TransactionId"/> để đối soát.
/// </remarks>
public interface IViettelMySignClient
{
    /// <summary>Liệt kê chứng thư số của người ký hiện tại.</summary>
    /// <exception cref="MySignException">Đăng nhập thất bại, lỗi Viettel hoặc lỗi kết nối.</exception>
    Task<IReadOnlyList<CertificateDto>> ListCertificatesAsync(CancellationToken ct = default);

    /// <summary>
    /// Ký các mã băm và chờ tới khi có chữ ký: chế độ <c>Polling</c> (mặc định) hỏi trạng thái định kỳ tới hết
    /// <c>Polling:TotalTimeout</c>; chế độ <c>Synchronous</c> chờ trong một lời gọi. Chữ ký trả về đúng thứ tự tài liệu.
    /// </summary>
    /// <exception cref="MySignException">Yêu cầu không hợp lệ, người ký từ chối, ký thất bại, vi phạm giao thức, lỗi kết nối
    /// (<see cref="MySignErrorCategory.Transport"/>; nếu xảy ra ở chính lời gọi signHash thì đừng tự gửi lại vì người ký có thể
    /// đã nhận lời nhắc). Khi hỏi trạng thái, lỗi kết nối tạm thời được coi là đang chờ tới hạn chót.</exception>
    /// <exception cref="MySignTimeoutException">Người ký không xác nhận kịp — cả chế độ <c>Synchronous</c> (Viettel trả hết giờ)
    /// lẫn <c>Polling</c> (trạng thái hết giờ hoặc hết <c>Polling:TotalTimeout</c>).</exception>
    Task<SignHashesResultDto> SignHashesAsync(SignHashesRequestDto request, CancellationToken ct = default);

    /// <summary>
    /// Kiểu hỏi trạng thái tách đôi, bước 1: gửi yêu cầu ký rồi trả ngay, không chờ người ký. Luôn dùng kiểu hỏi trạng thái,
    /// bất kể <c>SignMode</c>. SDK không giữ gì: lưu <see cref="BeginSignResultDto.TransactionId"/>, chuỗi chứng thư và danh
    /// sách <see cref="HashDocumentDto.DocumentId"/> theo đúng thứ tự để hỏi bằng <see cref="GetSignStatusAsync"/> (có thể ở
    /// request / tiến trình khác, cùng thông tin đăng nhập).
    /// </summary>
    /// <exception cref="MySignException">Đầu vào sai, lỗi đăng nhập/chứng thư hoặc Viettel từ chối yêu cầu.</exception>
    Task<BeginSignResultDto> SubmitSignHashesAsync(SignHashesRequestDto request, CancellationToken ct = default);

    /// <summary>
    /// Kiểu hỏi trạng thái tách đôi, bước 2: hỏi trạng thái giao dịch đúng một lần. Kết cục (chờ, đã ký, từ chối, hết hạn,
    /// thất bại) được trả trong <see cref="SignStatusDto"/>; chữ ký ghép theo vị trí với <paramref name="documentIds"/>.
    /// </summary>
    /// <param name="transactionId">Mã giao dịch từ <see cref="SubmitSignHashesAsync"/>.</param>
    /// <param name="documentIds">DocumentId theo đúng thứ tự đã gửi ở <see cref="SubmitSignHashesAsync"/>.</param>
    /// <exception cref="MySignException">
    /// Lỗi của chính lời gọi (mạng, xác thực, Viettel báo giao dịch không tồn tại/hết hạn, số chữ ký không khớp), kèm mã giao dịch.
    /// </exception>
    Task<SignStatusDto> GetSignStatusAsync(string transactionId, IReadOnlyList<string> documentIds, CancellationToken ct = default);

    /// <summary>
    /// Bắt đầu ký có callback: gửi yêu cầu rồi trả ngay mã giao dịch. Viettel báo kết quả sau qua hai endpoint callback
    /// của ứng dụng (<see cref="HandleCallbackTokenRequestAsync"/>, <see cref="HandleCallbackResultAsync"/>).
    /// </summary>
    /// <param name="request">Tài liệu cần ký.</param>
    /// <param name="tenantKey">Đơn vị (lab) sở hữu giao dịch; phải khớp đơn vị của client callback mà Viettel dùng.
    /// Mặc định <c>"default"</c> khớp client callback cấu hình trong <c>Viettel:MySign:Callback</c>.</param>
    /// <param name="ct">Huỷ lời gọi.</param>
    /// <exception cref="MySignException">Yêu cầu không hợp lệ, lỗi Viettel hoặc lỗi kết nối; nếu yêu cầu đã gửi nhưng không lưu
    /// được giao dịch chờ, lỗi mang <see cref="MySignException.TransactionId"/>.</exception>
    Task<BeginSignResultDto> BeginSignHashesAsync(SignHashesRequestDto request, string tenantKey = "default", CancellationToken ct = default);

    /// <summary>
    /// Xử lý request xác thực Viettel gửi tới endpoint callback của ứng dụng (thân JSON nguyên văn). Không ném lỗi với
    /// đầu vào sai; luôn trả phản hồi để ứng dụng ghi nguyên văn cho Viettel.
    /// </summary>
    Task<CallbackResponseDto> HandleCallbackTokenRequestAsync(string requestJson, CancellationToken ct = default);

    /// <summary>Xử lý request báo kết quả ký Viettel gửi tới endpoint callback của ứng dụng.</summary>
    /// <param name="bearerToken">Token trong header <c>Authorization: Bearer ...</c> (không kèm chữ "Bearer"); null nếu thiếu.</param>
    /// <param name="requestJson">Thân JSON nguyên văn.</param>
    /// <param name="ct">Huỷ lời gọi.</param>
    /// <returns><c>Response</c> để ghi nguyên văn cho Viettel; <c>Outcome</c> khác null khi có kết cục mới cần ứng dụng xử lý
    /// (kết cục cuối chỉ phát đúng một lần cho mỗi giao dịch).</returns>
    Task<(CallbackResponseDto Response, CallbackSignOutcomeDto? Outcome)> HandleCallbackResultAsync(
        string? bearerToken,
        string requestJson,
        CancellationToken ct = default);
}
