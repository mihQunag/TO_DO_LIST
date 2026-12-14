# Đặc tả Kỹ thuật (Technical Specification) — TodoWidget

Tài liệu này mô tả đầy đủ các yêu cầu về chức năng, giao diện, kiến trúc kỹ thuật và lộ trình triển khai cho phần mềm **TodoWidget** — ứng dụng quản lý To-Do List dạng desktop widget kiểu Rainmeter trên Windows.

---

## 1. Tổng quan & Mục tiêu sản phẩm

- **Tên dự án:** `TodoWidget` (`TO_DO_LIST`)
- **Mục tiêu:** Xây dựng một widget To-Do List hiển thị cố định trên màn hình desktop Windows giống Rainmeter, ưu tiên tối đa sự **đơn giản, gọn nhẹ, tiêu tốn ít RAM nhất và phản hồi tức thì**.
- **Ngôn ngữ giao diện:** Tiếng Anh (`English` only).
- **Quy trình phát triển:**
  1. **Giai đoạn 1 (Demo UI & Logic cốt lõi):** Hoàn thiện giao diện, hiệu ứng kính mờ, thao tác To-Do và biểu đồ thống kê dưới dạng cửa sổ demo để tinh chỉnh trải nghiệm thị giác.
  2. **Giai đoạn 2 (Desktop Widget kiểu Rainmeter):** Ghim cố định vào nền desktop, chạy ẩn dưới khay hệ thống (System Tray) và các tùy chọn widget.

---

## 2. Công nghệ & Kiến trúc

### 2.1. Tech Stack
- **Nền tảng:** `.NET 8.0` (`net8.0-windows`) với **C# WPF** (`UseWPF=true`, `OutputType=WinExe`).
- **Lý do lựa chọn:**
  - Chạy **native Windows** trong 1 tiến trình duy nhất, không nhúng nhân trình duyệt (Chromium/WebView2), giảm tối đa dung lượng RAM và thời gian khởi động so với Electron/Tauri.
  - Gọi trực tiếp Win32 / DWM API (`dwmapi.dll`, `user32.dll`) để dựng hiệu ứng kính trong suốt và ghim cửa sổ vào lớp nền desktop.
- **Kiến trúc phần mềm:** MVVM nhẹ (`Models` / `Services` / `ViewModels` / `Converters` / `Styles` / `Views`), không dùng thư viện bên thứ ba cồng kềnh.
- **Kiểm thử:** `xUnit` (`TodoWidget.Tests`).

### 2.2. Cấu trúc thư mục hiện tại
- `TodoWidget.sln`: Solution chính gồm 2 project `TodoWidget` và `TodoWidget.Tests`.
- `src/TodoWidget/`:
  - `Models/`: `TodoItem.cs`, `TodoState.cs`, `TodoFilter.cs`, `DailyStatBar.cs`
  - `Services/`: `TodoStore.cs` (nghiệp vụ & thống kê), `TodoPersistence.cs` (lưu/đọc JSON), `WindowBlurHelper.cs` (DWM/Acrylic Liquid Glass)
  - `ViewModels/`: `MainViewModel.cs`, `TodoItemViewModel.cs`
  - `Converters/`: `ValueConverters.cs`
  - `Styles/`: `PastelBrutalism.xaml`
  - `MainWindow.xaml` / `MainWindow.xaml.cs`: Giao diện chính và xử lý kéo thả / inline edit.
- `tests/TodoWidget.Tests/`:
  - `TodoStoreTests.cs`, `TodoPersistenceTests.cs`, `MainViewModelTests.cs`

---

## 3. Yêu cầu Giao diện & Phong cách Thiết kế

### 3.1. Phong cách tổng thể: Pastel Neo-Brutalism + Liquid Glass
- **Bố cục 1 khung duy nhất (Compact Single-Card):**
  - Loại bỏ tiêu đề lớn bên ngoài và loại bỏ hoàn toàn cột menu `OPEN` / các nút setting dư thừa.
  - Kích thước mặc định gọn nhẹ: **`340 × 310` px** (tối thiểu `285 × 240` px), hỗ trợ kéo góc để thay đổi kích thước.
- **Hiệu ứng Liquid Glass (kính lỏng trong suốt):**
  - Cửa sổ phải là **layered window** (`AllowsTransparency="True"`, `Background="Transparent"`, `WindowChrome GlassFrameThickness="0"`). Không dùng `DwmExtendFrameIntoClientArea`: trên Windows 11 vùng khung DWM mở rộng của cửa sổ không-layered bị vẽ thành nền trắng đặc (nguyên nhân cửa sổ bị đục).
  - Bật DWM `AccentEnableBlurBehind` (`AccentFlags = 0`, `GradientColor = 0`) qua `SetWindowCompositionAttribute`, kết hợp gradient phản sáng chéo (`LiquidGlassBrush`) và viền sáng specular bên trong (`LiquidGlassRimBrush`) để **nhìn xuyên rõ hình nền desktop phía sau**, không bị đục.
- **Khớp góc bo Windows 11 (không thừa góc):**
  - Layered window không được Windows 11 tự bo góc, nên vùng blur được cắt bằng `SetWindowRgn(CreateRoundRectRgn(...))` bán kính 8px (theo DPI, cập nhật khi resize), khớp `Border` ngoài `CornerRadius="8"`.
- **Không bóng chữ (Zero Text Shadow):**
  - Không sử dụng `DropShadowEffect` trên container chứa text nhằm tránh lỗi nhòe/bóng đôi trên nền kính trong suốt.
  - Tạo nét hoạt hình bằng viền đen đậm lệch góc phải-dưới (`BorderThickness="1.8,1.8,3.5,3.5"`).
- **Phông chữ & Bảng màu:**
  - **Font hoạt hình:** `Comic Sans MS` (fallback `Arial Rounded MT Bold`, `Segoe UI`).
  - **Màu pastel nổi bật trên nền kính:**
    - Nút `Add` & điểm nhấn: Hồng pastel (`#CCFFD1E3`).
    - Task chưa xong: Vàng kem pastel (`#88FAF3E3`).
    - Task đã xong & cột biểu đồ thường: Xanh mint pastel (`#88CCF2E8` / `#CC8CD8C7`).
    - Nét viền: Đen mực (`#1C1C1E`).
    - Chữ trên nền kính: Trắng đậm (`TextBrush` `#FFFFFFFF`, `MutedTextBrush` `#F0FFFFFF`, `FontWeight="Bold"`); chữ trên nền pastel (task, nút `Add`, ô sửa) giữ màu đen mực để dễ đọc.

### 3.2. Thành phần trong khung
1. **Header (cao 38px):**
   - Bên trái: Câu slogan mặc định `"Act Now, Simplify Life. ☕"` (chỉnh sửa qua menu chuột phải System Tray → `Edit Slogan`).
   - Góc trên bên phải: Nút chuyển đổi sang **Biểu đồ cột thống kê** (icon 3 cột) + nút đóng (`×`, ở bản demo).
2. **Thân khung (Body):**
   - **Chế độ Danh sách (List View):**
     - Thanh nhập việc mới + nút `Add` nằm **bên trong phần trên** của khung.
     - Nếu danh sách trống: để trống gọn gàng trên nền kính trong suốt.
     - Nếu có việc: hiển thị danh sách cuộn dọc gồm các thẻ task (checkbox tròn bên trái, nội dung ở giữa, nút `×` bên phải).
   - **Chế độ Thống kê (Stats View):**
     - Hiển thị thẻ tóm tắt (`Today: X   •   Last 7 days: Y`) và vùng biểu đồ cột 7 ngày gần nhất.
3. **Chân khung (Footer, cao 28px):**
   - Hiển thị số việc còn lại: `"{RemainingCount} items remaining"` (ẩn trống khi danh sách chưa có mục nào).

---

## 4. Yêu cầu Chức năng Cốt lõi

### 4.1. Quản lý công việc (To-Do)
- **Thêm việc mới:** Nhập nội dung vào ô `"Add a to-do item..."`, nhấn `Enter` hoặc bấm `Add` (tự trim khoảng trắng, bỏ qua chuỗi rỗng).
- **Hoàn thành / Hủy hoàn thành:** Click checkbox tròn để đổi trạng thái `IsCompleted`; thẻ tự đổi sang màu xanh mint và gạch ngang chữ.
- **Chỉnh sửa trực tiếp (Inline Edit):** Double-click vào câu slogan hoặc nội dung bất kỳ task nào để sửa; `Enter` hoặc mất focus để lưu, `Esc` để hủy.
- **Sắp xếp thứ tự:** Kéo thả (Drag & Drop) các thẻ task để đổi vị trí.
- **Xóa task:** Click nút `×` bên phải từng thẻ.
- **Tự động reset mỗi ngày mới:** Lưu `LastActiveDate` (`yyyy-MM-dd`) trong `todos.json`; khi mở ứng dụng vào ngày mới, khi chạy qua nửa đêm (timer 1 phút) hoặc khi máy vừa mở lại từ chế độ ngủ (`PowerModes.Resume`), danh sách task tự động reset 1 lần cho ngày mới nhưng vẫn giữ nguyên `Slogan` và `DailyCompletionHistory`.

### 4.2. Thống kê tiến độ bằng Biểu đồ cột
- **Ghi nhận lịch sử theo ngày:**
  - Mỗi lần tick hoàn thành một task, bộ đếm ngày hôm đó (`yyyy-MM-dd`) trong `DailyCompletionHistory` tăng `+1` và lưu `CompletedAt` trên `TodoItem`.
  - Bỏ tick hoàn thành sẽ trừ `-1` vào ngày đã ghi nhận `CompletedAt`.
  - **Xóa task đã hoàn thành không làm mất lịch sử** số lượt việc đã làm trong ngày đó.
- **Hiển thị biểu đồ:**
  - Nút ở góc trên bên phải chuyển đổi qua lại giữa **List View** và **7-Day Bar Chart View**.
  - Hiển thị 7 cột tương ứng 7 ngày gần nhất, tự động co giãn chiều cao cột theo ngày cao nhất (`maxBarHeight`), hiển thị số lượng trên đỉnh cột, nhãn ngày + `MM/dd` bên dưới; cột `Today` nổi bật màu hồng pastel.

### 4.3. Lưu trữ dữ liệu cục bộ
- Tự động lưu và tải trạng thái (`Slogan`, `LastActiveDate`, `Items`, `DailyCompletionHistory`) dưới dạng JSON UTF-8 tại:
  `%APPDATA%\TodoWidget\todos.json`
- Tự động lưu cấu hình widget (`Left`, `Top`, `Width`, `Height`, `IsPositionLocked`, `Opacity`, `StartWithWindows`) tại:
  `%APPDATA%\TodoWidget\settings.json`
- Tự tạo thư mục nếu chưa có; nếu file thiếu hoặc hỏng JSON thì khôi phục an toàn về giá trị mặc định mà không crash.

---

## 5. Yêu cầu Hành vi Desktop Widget (Giai đoạn 2 — Sau khi chốt Demo)

Khi hoàn thiện từ bản demo sang widget desktop thực thụ giống Rainmeter:

1. **Ghim dính cố định trên màn hình desktop:**
   - Nằm ở lớp nền desktop (dưới các cửa sổ làm việc khác), **không bị ẩn khi bấm `Win + D`** hoặc thu nhỏ tất cả cửa sổ.
   - Luôn hiển thị trên desktop (không cần nút đóng/thu gọn ra khay kiểu tạm thời).
2. **Ẩn khỏi Taskbar & Alt+Tab:**
   - Đặt `ShowInTaskbar="False"` và cờ Win32 `WS_EX_TOOLWINDOW` để widget không chiếm chỗ trên thanh Taskbar.
3. **System Tray & Menu ngữ cảnh:**
   - Thêm icon dưới khay hệ thống (System Tray) và menu chuột phải với các tùy chọn:
     - **Edit Slogan (Đổi slogan):** Mở chế độ chỉnh sửa trực tiếp câu slogan trên widget (`Enter` để lưu, `Esc` để hủy).
     - **Lock Position (Khóa vị trí):** Bật/tắt khả năng kéo di chuyển widget để tránh lỡ tay kéo lệch.
     - **Opacity (Độ mờ):** Điều chỉnh mức độ trong suốt tổng thể của widget và lưu lại cấu hình.
     - **Remember Position & Size:** Tự động lưu tọa độ (`Left`, `Top`) và kích thước (`Width`, `Height`) khi di chuyển/resize, khôi phục đúng vị trí khi mở lại.
     - **Start with Windows (Tự khởi động cùng Windows):** Bật/tắt đăng ký khởi động cùng hệ thống (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
     - **Exit:** Thoát hoàn toàn ứng dụng khi cần.

---

## 6. Quy tắc Kỹ thuật & Kiểm thử (Theo `AGENTS.md`)

- **Git & Commit:** Commit ngay sau mỗi thay đổi độc lập, thông điệp rõ ràng, ngắn gọn.
- **Testing:** Mọi thay đổi mã nguồn đều phải có unit test tương ứng trong `tests/TodoWidget.Tests/` và đảm bảo **100% test pass** (`dotnet test --nologo`) trước khi bàn giao.
