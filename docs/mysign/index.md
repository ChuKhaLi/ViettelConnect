---
title: MySign
layout: default
nav_order: 3
has_children: true
permalink: /mysign/
---

# ViettelConnect.MySign

Facade `IViettelMySignClient`: liệt kê chứng thư, ký mã băm (đồng bộ / hỏi trạng thái), bắt đầu ký có callback và xử lý hai endpoint callback.

> Kiểu ký hỏi trạng thái và đồng bộ đã chạy thành công với tài khoản MySign thật (15/12/2026); kiểu callback (tuỳ chọn) chưa kiểm với MySign thật.

## Hướng dẫn

- [Bắt đầu](./getting-started): cấu hình, DI, ký mã băm đầu tiên.
- [Các kiểu ký](./signing-modes): đồng bộ, hỏi trạng thái, callback.
- [Callback](./callback): hai endpoint đối tác và cách nối vào ASP.NET Core.
- [Lỗi](./errors): nhóm lỗi và cách xử lý.
- [Hướng dẫn ký PDF](./pdf-signing-guidance): ứng dụng tự dựng chữ ký PDF với chữ ký thô từ SDK.
