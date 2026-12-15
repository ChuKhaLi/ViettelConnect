---
title: Các kiểu ký
layout: default
parent: MySign
nav_order: 2
---

# Các kiểu ký

Cả ba kiểu đều chỉ ký mã băm và đều cần người ký xác nhận trên ứng dụng MySign. **Kiểu hỏi trạng thái và đồng bộ đã chạy thành công với MySign thật (15/12/2026); callback (tuỳ chọn) chưa.** Yêu cầu không được xác nhận hết hạn sau khoảng 2 phút.

| Kiểu | Cấu hình / gọi | Hành vi |
| --- | --- | --- |
| Đồng bộ | `SignMode = Synchronous`, `SignHashesAsync` | Một lời gọi `signHash` chờ tới khi người ký xác nhận. Thời gian chờ HTTP lấy từ `Advanced:HttpTimeout` (mặc định `Polling:TotalTimeout` + 1 phút). Không thử lại khi lỗi mạng/5xx vì sẽ gửi yêu cầu thứ hai tới điện thoại người ký. Người ký không xác nhận kịp (mã Viettel 58061) cũng ném `MySignTimeoutException` như chế độ hỏi trạng thái. |
| Hỏi trạng thái | `SignMode = Polling` (mặc định), `SignHashesAsync` | Gửi yêu cầu rồi hỏi `requests/status` mỗi `Polling:Interval` tới hết `Polling:TotalTimeout`. Trạng thái lạ hoặc rỗng, và lỗi kết nối tạm thời khi hỏi trạng thái, được coi là đang chờ; hết giờ thì ném `MySignTimeoutException` (kèm `TransactionId` và trạng thái thô cuối cùng), không treo vô hạn. Mỗi lần hỏi bị huỷ khi tới hạn chót, nên một lời gọi `requests/status` bị treo không kéo tổng thời gian quá `Polling:TotalTimeout` (cộng tối đa 1 giây dành cho lần hỏi cuối). |
| Hỏi trạng thái tách đôi | `SubmitSignHashesAsync` + `GetSignStatusAsync` | Như hỏi trạng thái nhưng ứng dụng tự hỏi: Submit trả ngay, mỗi lần GetStatus hỏi đúng một lần. Dùng khi không giữ được request/worker chờ ~2 phút. Xem mục dưới. |
| Callback | `BeginSignHashesAsync` + hai endpoint callback | Trả ngay `TransactionId`; Viettel báo kết quả qua endpoint của ứng dụng. Xem [Callback](./callback). |

## Hỏi trạng thái tách đôi

Dành cho ứng dụng không giữ được một request hay worker chờ người ký (vd proxy cắt request sau 60 giây). SDK không giữ
trạng thái nào giữa hai bước; hai bước có thể chạy ở hai request, hai tiến trình khác nhau, miễn cùng thông tin đăng nhập
(token được cache và dùng lại theo `ClientId|ProfileId|UserId`).

```csharp
// Bước 1 — request "Ký": gửi rồi trả ngay.
var submitted = await client.SubmitSignHashesAsync(new SignHashesRequestDto(documents));
// Lưu: submitted.TransactionId, submitted.Certificate.Chain, documents.Select(d => d.DocumentId) THEO ĐÚNG THỨ TỰ.

// Bước 2 — mỗi lần giao diện hỏi (vd 3 giây một lần): hỏi đúng một lần.
var status = await client.GetSignStatusAsync(transactionId, documentIds);
switch (status.Status)
{
    case SignTransactionStatus.Pending: /* hỏi lại sau */ break;
    case SignTransactionStatus.Succeeded: /* status.Signatures theo đúng thứ tự documentIds */ break;
    case SignTransactionStatus.Rejected:
    case SignTransactionStatus.TimedOut: /* dừng hỏi; ký lại nếu cần */ break;
    case SignTransactionStatus.Failed: /* status.FailureReason: SignFailed | InsufficientQuota | CertificateInvalid */ break;
}
```

- `SubmitSignHashesAsync` luôn dùng kiểu hỏi trạng thái, bất kể `SignMode`.
- `GetSignStatusAsync` trả mọi kết cục trong `SignStatusDto`; chỉ ném `MySignException` cho lỗi của chính lời gọi (mạng,
  xác thực, Viettel báo giao dịch không tồn tại / hết hạn — vd mã `58092`), kèm `TransactionId`.
- Chữ ký ghép theo vị trí với `documentIds`: truyền sai số lượng so với lúc Submit thì ném `ProtocolViolation`.
- Viettel hết hạn yêu cầu chưa xác nhận sau khoảng 2 phút. Viettel giữ kết quả của giao dịch **đã** xác nhận bao lâu thì
  chưa rõ (tài liệu không ghi): lưu chữ ký ngay khi nhận được, đừng dựa vào việc hỏi muộn.

## Thứ tự và tính toàn vẹn

Chữ ký trả về cùng thứ tự tài liệu của yêu cầu. Nếu Viettel trả số chữ ký khác số mã băm, SDK ném `MySignException` loại `ProtocolViolation` thay vì trả kết quả lệch.

## Giá trị `async` là chi tiết nội bộ

Mã `async` không lộ ra API công khai. Riêng kiểu hỏi trạng thái dùng giá trị mặc định 2 vì tài liệu Viettel tự mâu thuẫn; đổi bằng `Advanced:PollingAsyncCode` nếu Viettel xác nhận khác.
