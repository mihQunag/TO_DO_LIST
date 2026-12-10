# AGENTS.md — Hướng dẫn làm việc với dự án

Tài liệu này quy định các nguyên tắc bắt buộc khi làm việc trên dự án **TO_DO_LIST**. Mọi tác vụ phát triển, chỉnh sửa hoặc bảo trì đều phải ưu tiên tuân thủ các quy tắc dưới đây.

## 1. Quy tắc Git & Commit

- **Commit sau mỗi thay đổi độc lập:** Mỗi khi hoàn thành một thay đổi nhỏ, rõ ràng (tính năng, sửa lỗi, cấu hình, tài liệu...), phải thực hiện `git commit` ngay lập tức.
- **Mục đích:** Đảm bảo lịch sử thay đổi minh bạch và có thể khôi phục (rollback) nhanh chóng nếu phát sinh lỗi.
- **Thông điệp commit:** Viết ngắn gọn, rõ ràng, mô tả đúng nội dung đã thay đổi.

## 2. Quy tắc Kiểm thử (Testing)

- **Cập nhật test tương ứng:** Sau mỗi thay đổi về mã nguồn, bắt buộc phải viết mới hoặc cập nhật các bài test liên quan để phản ánh đúng hành vi mới.
- **Đảm bảo 100% test đạt trước khi bàn giao:** Trước khi báo hoàn thành hoặc bàn giao kết quả cho người dùng, phải chạy toàn bộ bộ test và xác nhận tất cả các bài test đều vượt qua (pass) mà không có lỗi.
