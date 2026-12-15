namespace ViettelConnect.MySign.Client.Dtos;

/// <summary>
/// Kết quả bắt đầu ký không chờ (callback qua <c>BeginSignHashesAsync</c>, hoặc hỏi trạng thái tách đôi qua
/// <c>SubmitSignHashesAsync</c>): mã giao dịch để đối chiếu kết quả sau này và chứng thư đã chọn (giữ chuỗi chứng thư để nhúng chữ ký).
/// </summary>
public sealed record BeginSignResultDto(string TransactionId, CertificateDto Certificate);
