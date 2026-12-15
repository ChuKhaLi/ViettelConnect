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
| Callback | `BeginSignHashesAsync` + hai endpoint callback | Trả ngay `TransactionId`; Viettel báo kết quả qua endpoint của ứng dụng. Xem [Callback](./callback). |

## Thứ tự và tính toàn vẹn

Chữ ký trả về cùng thứ tự tài liệu của yêu cầu. Nếu Viettel trả số chữ ký khác số mã băm, SDK ném `MySignException` loại `ProtocolViolation` thay vì trả kết quả lệch.

## Giá trị `async` là chi tiết nội bộ

Mã `async` không lộ ra API công khai. Riêng kiểu hỏi trạng thái dùng giá trị mặc định 2 vì tài liệu Viettel tự mâu thuẫn; đổi bằng `Advanced:PollingAsyncCode` nếu Viettel xác nhận khác.
