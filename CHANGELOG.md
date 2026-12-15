# Changelog

All notable changes to ViettelConnect will be documented here. This project follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.0.1] - 2026-12-15

### Changed

- Gói NuGet có icon; README có badge, link tuyệt đối (hiển thị đúng trên nuget.org), mục Cài đặt và Phát hành.

## [1.0.0] - 2026-12-15

Bản phát hành đầu tiên. Kiểu ký hỏi trạng thái và đồng bộ đã chạy thành công với tài khoản MySign thật (15/12/2026); kiểu callback (tuỳ chọn) có trong gói nhưng mới kiểm với máy chủ MySign giả trong repo.

### Added

- `ViettelConnect.MySign`: liệt kê chứng thư, ký mã băm SHA-256 (đồng bộ, hỏi trạng thái, callback) qua `IViettelMySignClient` và `AddViettelMySign`.
- Samples: `ViettelConnect.MySign.Sample.Console` và `ViettelConnect.MySign.Sample.Api` (hai endpoint callback).
- Trang tài liệu `docs/` (just-the-docs), gồm hướng dẫn ký PDF bằng thư viện của ứng dụng.
- Test `RealAccount` (bỏ qua khi thiếu `VIETTEL_MYSIGN_*`), workflow `integration.yml` (chạy tay) và `release.yml` (chưa dùng).
- Mã lỗi `59009` (user_id không tồn tại / chưa kích hoạt, quan sát với MySign thật) thuộc nhóm `Authentication`, kèm gợi ý trong thông điệp lỗi.
- Bộ che log che thêm `phone_number` và `subscriber_id` (thông tin người ký trong phản hồi `certificates/info`).
