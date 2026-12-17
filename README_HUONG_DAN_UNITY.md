# Hướng dẫn mở & chơi thử Paint Block Jam (Unity 6.3 LTS)

Dự án **Paint Block Jam** nằm hoàn toàn độc lập trong thư mục `PaintBlockJam\PaintBlockJamUnity` (không ảnh hưởng tới các dự án khác), không yêu cầu package ngoài từ Asset Store và đã được kiểm chứng biên dịch C# (`0 lỗi, 0 cảnh báo`) bằng Roslyn của **Unity 6.3 LTS (`6000.3.30f1`)**.

---

## 1. Cách mở & chạy trong Unity (3 bước)

1. Mở **Unity Hub** → chọn **Add → Add project from disk** → trỏ tới thư mục:
   `D:\Tải Full file này về nhớ\PaintBlockJam\PaintBlockJamUnity`
   *(Chọn đúng phiên bản Editor **6000.3.30f1**).*
2. Khi Unity mở xong, trên thanh menu phía trên bấm:
   **`PaintBlockJam → 1. Build Full Game Scene`**
   - Tool tự tạo toàn bộ Camera 2D, Board, Mobile HUD 9:16, Audio tổng hợp và lưu scene tại `Assets/Scenes/PaintBlockMain.unity`.
3. Chuyển cửa sổ **Game** sang tỉ lệ dọc **`9:16 (1080x1920)`** (hoặc `Full HD Portrait`), rồi bấm **Play (▶)**!

> Nếu muốn test lại từ đầu (reset sao, xu và booster), bấm menu **`PaintBlockJam → 2. Reset Save Data (12 Levels)`**.

---

## 2. Điều khiển & Phím tắt kiểm thử

- **Chuột trái (kéo thả):** Trượt khối màu trên lưới. Kéo khối cùng màu áp sát vào Cổng ở mép bảng để thoát khối.
- **`Z`:** Dùng Booster **Undo** (hoàn tác cả vị trí, màu khối và số lượt Ô Sơn).
- **`R`:** Chơi lại màn hiện tại ngay lập tức.
- **`M`:** Bật / Tắt âm thanh (Mute).
- Toàn bộ **12 Level Demo** đều được mở sẵn trên màn hình chọn màn để HR / Lead GD có thể nhảy thẳng vào kiểm tra từng giai đoạn thiết kế (Lv 1–3 Core, Lv 4–6 Sơn Vô Hạn & Bẫy Cổng Hẹp, Lv 7–9 Sơn Có Lượt & Relief, Lv 10–12 Arrow + Ice + Boss).

---

## 3. Cấu trúc bộ hồ sơ Portfolio trong thư mục `PaintBlockJam`

- `PaintBlockJamUnity/` — Mã nguồn Unity 6 playable (8 file C# chia rõ `Data/`, `Core/`, `UI/`, `Editor/`).
- `PaintBlockJam_GDD_And_Roadmap300.md` — Game Design Document đầy đủ (Core Loop Flowchart, phân tích Luật Cách 2 chống exploit, bảng 12 Level đã kiểm chứng A*, Roadmap 300+ Level, Economy).
- `PaintBlockJam_Level_Balancing.xlsx` — File Excel Balancing có công thức tự tính và biểu đồ đường cong độ khó (Difficulty Curve), Roadmap 300+ Level và bảng Coin Sink/Source.
