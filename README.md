# ViettelConnect

[![NuGet](https://img.shields.io/nuget/v/ViettelConnect.MySign?logo=nuget&label=ViettelConnect.MySign)](https://www.nuget.org/packages/ViettelConnect.MySign)
[![NuGet downloads](https://img.shields.io/nuget/dt/ViettelConnect.MySign?logo=nuget&label=downloads)](https://www.nuget.org/packages/ViettelConnect.MySign)
[![CI](https://github.com/ChuKhaLi/ViettelConnect/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/ChuKhaLi/ViettelConnect/actions/workflows/ci.yml)
[![Release](https://github.com/ChuKhaLi/ViettelConnect/actions/workflows/release.yml/badge.svg)](https://github.com/ChuKhaLi/ViettelConnect/actions/workflows/release.yml)
[![.NET 8 | 10](https://img.shields.io/badge/.NET-8%20%7C%2010-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](https://github.com/ChuKhaLi/ViettelConnect/blob/main/LICENSE)

[NuGet](https://www.nuget.org/packages/ViettelConnect.MySign) ·
[Tài liệu](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/getting-started.md) ·
[Các kiểu ký](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/signing-modes.md) ·
[Xử lý lỗi](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/errors.md) ·
[Callback](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/callback.md) ·
[Ký PDF](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/pdf-signing-guidance.md) ·
[Changelog](https://github.com/ChuKhaLi/ViettelConnect/blob/main/CHANGELOG.md) ·
[Releases](https://github.com/ChuKhaLi/ViettelConnect/releases)

Community .NET SDK cho dịch vụ chữ ký số từ xa **Viettel MySign** (`ViettelConnect.MySign`): ký mã băm SHA-256, người ký duyệt từng yêu cầu trên ứng dụng MySign.

> Kiểu ký **hỏi trạng thái** (`async = 2`, mặc định) và **đồng bộ** (`async = 0`) đã chạy thành công với tài khoản MySign thật (15/12/2026): đăng nhập, liệt kê chứng thư, ký mã băm, chữ ký kiểm được bằng khoá công khai của chứng thư. Kiểu **hỏi trạng thái tách đôi** (`SubmitSignHashesAsync` + `GetSignStatusAsync`, dùng cùng các lời gọi Viettel) và kiểu **callback** (`async = 3`, tuỳ chọn) có trong gói nhưng **chưa chạy với MySign thật** — mới kiểm với máy chủ MySign giả trong repo.

Giấy phép: MIT. Dự án cộng đồng, không liên kết với Viettel-CA.

## Thao tác hỗ trợ

| Thao tác | API | Ghi chú |
| --- | --- | --- |
| Liệt kê chứng thư | `ListCertificatesAsync` | Kèm chuỗi chứng thư DER. |
| Ký mã băm, đồng bộ | `SignHashesAsync` với `SignMode = Synchronous` | Một lời gọi chờ người ký xác nhận. Đã ký thật được (15/12/2026). |
| Ký mã băm, hỏi trạng thái | `SignHashesAsync` với `SignMode = Polling` (mặc định) | Đã ký thật được với `async = 2` (15/12/2026). |
| Ký mã băm, hỏi trạng thái tách đôi | `SubmitSignHashesAsync` + `GetSignStatusAsync` | Submit trả ngay mã giao dịch; ứng dụng tự hỏi, mỗi lần một lời gọi. Dùng khi không giữ được request chờ người ký. Chưa chạy thật. |
| Ký mã băm, callback | `BeginSignHashesAsync` + `HandleCallbackTokenRequestAsync` + `HandleCallbackResultAsync` | Ứng dụng host hai endpoint. Tuỳ chọn; chưa chạy thật. |

Phạm vi: chỉ SHA-256 hash. SDK không dựng chữ ký PDF và không kèm thư viện PDF (xem [hướng dẫn ký PDF](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/pdf-signing-guidance.md)). Thông tin đăng nhập theo từng người ký và từng đơn vị (lab).

## Cài đặt

```
dotnet add package ViettelConnect.MySign
```

Nhắm `net8.0` và `net10.0` (dùng được cho mọi ứng dụng .NET 8 trở lên). Phụ thuộc chỉ gồm `Microsoft.Extensions.*` cùng major với framework (8.x cho net8, 10.x cho net10); không kèm thư viện PDF.

## Dùng thử

```csharp
services.AddViettelMySign(configuration);   // mục "Viettel:MySign"

var result = await client.SignHashesAsync(new SignHashesRequestDto(
    [new HashDocumentDto("doc-1", "Biên bản thí nghiệm", sha256)]));
```

Bí mật đọc từ user-secrets hoặc biến môi trường, không ghi vào file. Xem [bắt đầu](https://github.com/ChuKhaLi/ViettelConnect/blob/main/docs/mysign/getting-started.md), `samples/ViettelConnect.MySign.Sample.Console` (liệt kê chứng thư, ký mã băm một file) và `samples/ViettelConnect.MySign.Sample.Api` (hai endpoint callback).

> **Sample API chỉ để demo:** endpoint `POST /viettel/sign` của `Sample.Api` **không có xác thực** — ai gọi được nó đều đẩy được lời nhắc ký lên điện thoại người ký đã cấu hình. Ứng dụng thật phải bảo vệ endpoint khởi tạo ký (xác thực, kiểm tra người dùng đúng là người ký, chống lạm dụng). Sample trả 400 cho lỗi `Validation` (đầu vào của người gọi), 502 cho các lỗi MySign khác.

## Cấu trúc

```
src/
  ViettelConnect.MySign.Domain/          lỗi, kiểu giá trị
  ViettelConnect.MySign.Application/     use case + cổng
  ViettelConnect.MySign.Infrastructure/  wire client, HttpClient, options, DI
  ViettelConnect.MySign.Client/          facade + DTO công khai (gói ViettelConnect.MySign)
samples/                                 console và minimal API
tests/
  ViettelConnect.MySign.UnitTests/       không mạng
  ViettelConnect.MySign.IntegrationTests/ máy chủ MySign giả; RealAccount/ bỏ qua nếu thiếu env
docs/                                    trang tài liệu (just-the-docs)
```

## Build và test

```
dotnet build ViettelConnect.slnx
dotnet test ViettelConnect.slnx
dotnet format ViettelConnect.slnx --verify-no-changes
```

Test tài khoản thật (`RealAccount`) chỉ chạy khi có đủ `VIETTEL_MYSIGN_CLIENT_ID`, `VIETTEL_MYSIGN_CLIENT_SECRET`, `VIETTEL_MYSIGN_PROFILE_ID`, `VIETTEL_MYSIGN_USER_ID` (tuỳ chọn `VIETTEL_MYSIGN_BASE_URL`); người ký phải xác nhận trên điện thoại. Thiếu biến thì test hiện Skipped. `VIETTEL_MYSIGN_USER_ID` là tên tài khoản MySign của người ký — với tài khoản cá nhân thực tế là **số CCCD, không kèm tiền tố** (không phải email, số điện thoại hay dạng `MST_...` như ví dụ trong tài liệu). Workflow `integration.yml` chỉ chạy tay.

## Phát hành

Chỉ chủ dự án phát hành: cập nhật `Version` và mục mới trong [CHANGELOG](https://github.com/ChuKhaLi/ViettelConnect/blob/main/CHANGELOG.md), merge, rồi đẩy tag `vX.Y.Z`. Workflow `release.yml` build, chạy test, đóng gói, **chờ duyệt** (environment `nuget-publish`), rồi đẩy lên nuget.org bằng Trusted Publishing (OIDC, không dùng API key) và tạo GitHub Release. API công khai theo SemVer từ 1.0.0.

## Câu hỏi gửi Viettel

Đã có câu trả lời (xem [Quan sát khi chạy với MySign thật](#quan-sát-khi-chạy-với-mysign-thật-15122026)):
môi trường thử / `profile_id` (1, 3), thời gian chờ xác nhận (4), giá trị `async` (7), `document_id` (9),
thời gian chặn của ký đồng bộ (12).

Còn mở:

2. `client_id`/`client_secret` cấp theo đơn vị dùng (mỗi lab) hay một cặp cho cả phần mềm?
5. Tài liệu "ký tự động / lưu phiên" (liên kết trên web đang 404) và điều kiện được bật.
6. Callback: URL callback khai trong form đăng ký tích hợp hoặc qua đầu mối Viettel (request `signHash` không mang URL). Còn chưa rõ: Viettel gọi API xác thực callback bằng cặp `client_id`/`client_secret` nào (tài liệu mục 3.1 vừa ghi "Mysign cấp" vừa ghi "Do đối tác cung cấp"), có cần whitelist IP / chứng chỉ không.
8. Tên trường `SAD` trong request `signHash` không có trong các bảng tham số của tài liệu (chỉ suy ra từ các mã lỗi 58064, 58065, 58089 nói về SAD). Tên trường chính xác là gì, khi nào bắt buộc?
10. Endpoint callback: tài liệu ghi phương thức GET nhưng ví dụ có thân JSON; và ghi mã HTTP 400/500 cho lỗi token, trong khi SDK trả HTTP 200 kèm `status_code` khác `"00"`. Viettel mong đợi điều nào?
11. Viettel có gửi lại callback kết quả nếu phản hồi có `status_code` khác `"00"` không? (SDK trả `"02"` cho bản gửi trùng sau khi giao dịch đã hoàn tất.)
13. Kết quả của giao dịch **đã** được người ký xác nhận còn hỏi được qua `requests/status` trong bao lâu (tài liệu chỉ có mã `58092` "transaction is expired")?

### Đối chiếu với code demo của Viettel (Phụ lục 5 tài liệu v1.8)

Đã đọc mã nguồn hai bản demo Viettel đính kèm tài liệu (.NET Framework và Java). Code demo không
nằm trong repo này. Kết quả đối chiếu:

- Khớp với SDK: đường dẫn `ras/v1/login`, `certificates/info`, `signHash`; tên trường đăng nhập và
  ký (`client_id`, `client_secret`, `profile_id`, `user_id`, `credentialID`, `numSignatures`,
  `documents`, `hash`, `hashAlgo`, `signAlgo`, `async`); `certificates: "chain"`, `certInfo`,
  `authInfo`; phản hồi chứng thư là mảng; OID SHA-256/RSA; `document_name` là base64 của chuỗi
  UTF-8; header `Authorization: Bearer`.
- `document_id` (câu 9): cả hai demo đều gửi **số nguyên**. SDK đã đổi theo: gửi số thứ tự 1..n
  (JSON number) theo thứ tự tài liệu trong yêu cầu và tự ánh xạ ngược về `DocumentId` của ứng dụng
  khi nhận kết quả (callback chấp nhận id dạng số hoặc chuỗi số). Đã ký thật được với cách gửi này
  (15/12/2026).
- Số serial chứng thư trong demo là `serialNumber` (tài liệu ghi `SerialNumber`) — SDK đọc không
  phân biệt hoa thường nên không ảnh hưởng. `expires_in` được demo đọc kiểu số; SDK chấp nhận cả số lẫn chuỗi.
- Câu 12: demo chỉ dùng ký đồng bộ (`async = 0`) với thời gian chờ HTTP 120 giây.
- Demo **không** dùng ký bất đồng bộ, `requests/status` hay callback, nên câu 7, 10, 11 vẫn chưa
  có câu trả lời.

### Quan sát khi chạy với MySign thật (15/12/2026)

- Câu 1/3: Viettel cấp `client_id`/`client_secret`/`profile_id` (`adss:ras:profile:001`) cho **hệ thống
  tích hợp**, dùng ngay base URL chính `https://remotesigning.viettel.vn`; không có môi trường thử riêng.
  `user_id` không đi kèm — là tên tài khoản MySign của người ký (tài khoản cá nhân: số CCCD trơn).
- Câu 7: `async = 2` hoạt động cho kiểu hỏi trạng thái (mặc định của SDK).
- Câu 12: ký đồng bộ (`async = 0`) chạy thật được; Viettel giữ kết nối tới khi người ký xác nhận, hoặc
  khoảng **2 phút** rồi trả HTTP 400 mã `58061` (SDK ném `MySignTimeoutException`). Thời gian chờ HTTP
  mặc định của SDK (`Polling:TotalTimeout` + 1 phút) dư cho việc này.
- Câu 4: yêu cầu ký không được xác nhận hết hạn sau khoảng **2 phút**; `requests/status` khi đó trả
  trạng thái hết hạn (SDK ném `MySignTimeoutException`).
- `user_id` sai, hoặc tài khoản/chứng thư chưa kích hoạt xong: HTTP 404, mã **`59009`** "User ID does
  not exist" (không có trong tài liệu v1.8). Ngay sau khi chứng thư vừa được cấp có thể gặp mã này vài
  phút; lần ký đầu tiên sau khi cấp cũng có thể không hiện trên ứng dụng và hết hạn — thử lại.
- `certificates/info` trả `serialNumber` (chữ thường; tài liệu viết không nhất quán), có `phone_number`,
  `subscriber_id`, `sign_package` như tài liệu, và thêm `main_product_code` không có trong tài liệu. SDK
  không dùng các trường này; `phone_number`/`subscriber_id` được che nếu xuất hiện trong log.
- Đăng nhập trả `{"access_token": ..., "expires_in": 3600}` (không có `token_type`).
