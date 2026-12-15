---
title: Trang chủ
layout: default
nav_order: 1
description: "Community .NET SDK cho chữ ký số từ xa Viettel MySign: ký mã băm SHA-256."
permalink: /
---

# ViettelConnect
{: .fs-9 }

Community .NET SDK cho dịch vụ chữ ký số từ xa **Viettel MySign**: ứng dụng gửi mã băm SHA-256, người ký xác nhận trên ứng dụng MySign, SDK trả chữ ký thô và chuỗi chứng thư.
{: .fs-5 .fw-300 }

> Kiểu ký **hỏi trạng thái** (`async = 2`, mặc định) và **đồng bộ** (`async = 0`) đã chạy thành công với tài khoản MySign thật (15/12/2026): đăng nhập, liệt kê chứng thư, ký mã băm, chữ ký kiểm được bằng khoá công khai của chứng thư. Kiểu **hỏi trạng thái tách đôi** (`SubmitSignHashesAsync` + `GetSignStatusAsync`, dùng cùng các lời gọi Viettel) và kiểu **callback** (`async = 3`, tuỳ chọn) có trong gói nhưng **chưa chạy với MySign thật** — mới kiểm với máy chủ MySign giả trong repo.

[Bắt đầu với MySign](./mysign/getting-started){: .btn .btn-primary .fs-5 .mb-4 .mb-md-0 .mr-2 }
[NuGet](https://www.nuget.org/packages/ViettelConnect.MySign){: .btn .fs-5 .mb-4 .mb-md-0 .mr-2 }
[Xem trên GitHub](https://github.com/ChuKhaLi/ViettelConnect){: .btn .fs-5 .mb-4 .mb-md-0 }

```
dotnet add package ViettelConnect.MySign
```

---

## Phạm vi

- Chỉ ký **mã băm SHA-256**; SDK không đọc, không dựng, không gắn chữ ký vào tài liệu và không kèm thư viện PDF.
- Các kiểu nhận kết quả: đồng bộ, hỏi trạng thái định kỳ (mặc định), hỏi trạng thái tách đôi (ứng dụng tự hỏi, không giữ request chờ), callback.
- Thông tin đăng nhập theo từng người ký và từng đơn vị (lab), không giả định một cặp `client_id`/`client_secret` cho cả tiến trình.

## Mục lục

- [Kiến trúc](./architecture)
- [MySign](./mysign/): bắt đầu, các kiểu ký, callback, lỗi, hướng dẫn ký PDF.
