---
name: aspnet-core-convention
description: Skill Convention for ASP.NET Core — áp dụng khi viết, sửa hoặc refactor mã C# / ASP.NET Core trong dự án.
---

# Skill Convention for ASP.NET Core

Áp dụng skill này khi viết, sửa hoặc refactor mã trong dự án ASP.NET Core. Trước khi sửa, xem convention của repository và các API trong `Lib.Utils` nếu dự án có thư viện này.

## Quy tắc

- Hạn chế tối đa việc tự tạo hàm xử lý mới. Ưu tiên dùng các hàm, class và model phù hợp đã có trong `Lib.Utils`; kiểm tra chữ ký và hành vi thực tế trước khi dùng.
- Giữ logic trong hàm đang xử lý khi vẫn đọc được và đúng trách nhiệm. Không tách private helper chỉ để rút ngắn hàm, đặt tên cho một đoạn code, hoặc chuyển phần xử lý dùng một lần ra cấp class. Chỉ tạo method mới khi cấu trúc framework, hợp đồng API hoặc nhu cầu tái sử dụng thực sự đòi hỏi.
- Viết đầy đủ cặp ngoặc nhọn `{}` cho các khối lệnh, kể cả `if`/`else`, vòng lặp và các nhánh chỉ có một câu lệnh. Tránh cú pháp `=>` thay cho thân khối đầy đủ ở method, property và lambda khi có thể.
- Khi sao chép dữ liệu giữa các model, gán thủ công từng trường ngay tại nơi sử dụng, ví dụ `new TargetModel() { FieldA = source.FieldA, FieldB = source.FieldB };` hoặc tạo đối tượng rồi gán từng thuộc tính. Không tạo method riêng chỉ để copy hoặc map dữ liệu.
- Ưu tiên trình bày mỗi câu lệnh trên một dòng; tránh ngắt một câu lệnh thành nhiều dòng. Nếu câu lệnh quá dài, phân tích và tách thành hai câu lệnh riêng, mỗi câu lệnh trên một dòng, thay vì chỉ xuống dòng trong cùng một câu lệnh. Giữ nguyên hành vi và ưu tiên dùng biến trung gian ngay trong hàm đang xử lý.
- Khi truyền Model vào hàm hoặc method, phải khởi tạo Model thành một biến cục bộ có tên rõ nghĩa trước, rồi truyền biến đó vào lời gọi. Không khởi tạo Model trực tiếp trong danh sách tham số, kể cả bằng `new Model(...)`, `new Model() { ... }` hoặc cú pháp `new(...)` suy luận kiểu.
- Khi khai báo hàm, method hoặc constructor của class, phải đặt toàn bộ danh sách tham số trên cùng một dòng với tên hàm, method hoặc constructor. Không wrap hoặc xuống dòng sau dấu ngoặc mở, giữa các tham số hay trước dấu ngoặc đóng, kể cả khi chữ ký dài.
- Tuân theo convention chính thức của Microsoft cho C# và ASP.NET Core, đồng thời giữ nhất quán với convention hiện có của repository.
- Trước khi hoàn tất, xem lại mã mới thêm để bỏ các hàm xử lý, private helper và thành viên cấp class không cần thiết.
