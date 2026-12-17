# Paint Block Jam (`PaintBlockJam`)

> **Mobile Puzzle (Color Block Jam + Twist Ô Nhuộm Màu)** — Portfolio Demo (Game Design + A\* Level Verification + Excel Balancing + Unity 6 Playable Prototype)

[![Unity](https://img.shields.io/badge/Engine-Unity%206.3%20LTS%20(C%23)-000000?logo=unity)](./PaintBlockJamUnity/)
[![Genre](https://img.shields.io/badge/Genre-Mobile%20Puzzle%20(Sliding%20Jam)-2563EB)](#điểm-nhấn-thiết-kế-luật-cách-2)
[![Levels](https://img.shields.io/badge/Levels-12%20A*%20Verified%20%7C%20Roadmap%20320%2B-10B981)](#chi-tiết-12-level-demo)

---

## Hồ sơ Portfolio trong Repository

| Tài liệu / Dự án | Mô tả | Liên kết |
| :--- | :--- | :--- |
| **Game Design Document (GDD)** | Core Loop & Monetization Flowchart, phân tích Ô Sơn Cách 2 (chống exploit), chi tiết 12 Level & **Roadmap mở rộng 320+ Level** | [PaintBlockJam_GDD_And_Roadmap300.md](./PaintBlockJam_GDD_And_Roadmap300.md) |
| **Game Balancing Workbook (Excel)** | 3 sheet công thức động + biểu đồ: *Đường cong độ khó Sawtooth (12 Lv)*, *Roadmap 320+ Level*, *Kinh tế Xu, Booster & Fail Offer* | [PaintBlockJam_Level_Balancing.xlsx](./PaintBlockJam_Level_Balancing.xlsx) |
| **Market Analyzer Tool (HTML5)** | Công cụ đối chiếu 11 dòng Puzzle (Emerging vs Tier-1), quét Live **Apple App Store RSS (`genre=7012`)** & ngoại suy xu hướng **Q1/2027** | [Puzzle_HybridCasual_Market_Analyzer.html](./MarketResearchTool/Puzzle_HybridCasual_Market_Analyzer.html) |
| **Unity 6 Playable Project** | Mã nguồn C# sạch (không package ngoài), 12 màn đã dựng sẵn Scene, UI `9:16` (`1080×1920`), âm thanh procedural & 1-click Scene Builder | [PaintBlockJamUnity/](./PaintBlockJamUnity/) · [Hướng dẫn mở Unity](./README_HUONG_DAN_UNITY.md) |

---

## Điểm nhấn Thiết kế (Luật Cách 2)

1. **Lõi Color Block Jam + Luật Cổng Hẹp:** Trượt các khối hình học (`1×1`, `1×2`, `2×2`, chữ `L`) vào cổng cùng màu ở mép bảng. Khối chỉ thoát khi **toàn bộ mặt tiếp xúc nằm gọn trong chiều dài cổng** → Cổng rộng `1 ô` tự động chặn khối `2×2` ngay cả khi cùng màu.
2. **Twist Ô Nhuộm Màu trên sàn (Paint Tile):**
   - **Ô Sơn Vô Hạn (`∞`):** Luôn đổi màu mọi khối đi qua; đóng vai trò 2 chiều vừa là *công cụ mở màu thoát cổng*, vừa là *bẫy không gian* buộc khối lớn đi vòng để không bị biến thành màu có cổng hẹp.
   - **Ô Sơn Có Lượt (`1`, `2`):** Áp dụng **quy tắc chống exploit — CHỈ trừ 1 lượt khi nhuộm khối KHÁC MÀU** (khối đã cùng màu đi qua tốn **0 lượt**, chặn đứng việc lắc qua lại để xóa bẫy rẻ tiền), đồng thời mở ra kỹ thuật chủ đích *"hút sạch bẫy sơn để mở đường"* ở **Level 7**.
3. **Kết hợp chéo mở rộng 300+ màn:** Tích hợp **Khối 1 chiều (`↔ / ↕`)** (Lv 10), **Khối Đóng Băng (`❄N`)** tan dần khi thoát các khối khác (Lv 11), và **Boss Level** tổng hợp toàn bộ cơ chế (Lv 12).
4. **Hệ thống Booster & Monetize Hybrid-Casual:**
   - **Undo (`Z`):** Khôi phục toàn trạng thái (vị trí, màu cũ của khối và số lượt còn lại của Ô Sơn).
   - **Freeze (`+15s`):** Đóng băng đồng hồ đếm ngược.
   - **Hammer:** Đập vỡ 1 khối bất kỳ và làm tan 1 lớp băng cho các khối còn lại.
   - **Fail Offer (`+20s / 40 Xu`):** Kích hoạt khi hết giờ ở trạng thái "suýt thắng".

---

## Chi tiết 12 Level Demo

Toàn bộ 12 level được kiểm chứng tự động bằng **A\* Optimal Solver** để đảm bảo **0 lỗi chồng ô** và lấy chính xác **Optimal Moves** làm mốc chấm 3 sao (`Par = Optimal + 2`):

- **Lv 1–3 (`Tutorial / Normal`):** Làm quen Cổng màu, thứ tự mở đường, khối `2×2` và khối chữ `L` (`4×4` → `5×5`).
- **Lv 4–6 (`Mechanic / Normal / Hard`):** Mở khóa **Ô Sơn Vô Hạn (`∞`)**, bẫy Cổng Hẹp 1 ô và đỉnh khó đầu tiên *Song Sơn Đổi Hướng*.
- **Lv 7–9 (`Mechanic / Normal / Relief`):** Mở khóa **Ô Sơn Có Lượt (`×1`, `×2`)**, kỹ thuật hút bẫy, ngân sách 2 lượt sơn và màn **Relief** giải tỏa đối xứng.
- **Lv 10–12 (`Mechanic / Hard / Boss`):** Mở rộng lưới `6×6`, kết hợp **Khối 1 chiều (`↔/↕`)**, **Khối Băng (`❄2`)** và **Boss Level** hội tụ toàn bộ cơ chế.

---

## Cách mở & chơi thử trong Unity (3 bước)

1. Clone repository và mở thư mục **`PaintBlockJamUnity/`** bằng **Unity Hub** (**Unity 6.3 LTS — `6000.3.30f1`**).
2. Mở trực tiếp `Assets/Scenes/PaintBlockMain.unity` *(hoặc chọn menu **`PaintBlockJam` → `1. Build Full Game Scene`** để dựng lại từ đầu)*.
3. Chuyển cửa sổ **Game** sang tỉ lệ dọc **`9:16` (`1080×1920`)** rồi bấm **Play (`▶`)**.

### Phím tắt kiểm thử nhanh
- **Chuột trái (kéo thả):** Trượt khối trên lưới
- **`Z`:** Dùng Undo &nbsp;|&nbsp; **`R`:** Chơi lại màn &nbsp;|&nbsp; **`M`:** Bật/tắt âm thanh

---

## Cấu trúc thư mục

```text
PaintBlockJam/
├── README.md                              # Tổng quan Portfolio
├── PaintBlockJam_GDD_And_Roadmap300.md    # GDD + Flowchart + Roadmap 320+ Level
├── PaintBlockJam_Level_Balancing.xlsx     # Excel Balancing (3 Sheet + Biểu đồ)
├── README_HUONG_DAN_UNITY.md              # Hướng dẫn mở & chơi thử
├── MarketResearchTool/
│   └── Puzzle_HybridCasual_Market_Analyzer.html # Công cụ phân tích & dự báo Q1/2027
└── PaintBlockJamUnity/                    # Dự án Unity 6.3 LTS (C#)
    ├── Assets/
    │   ├── Scenes/PaintBlockMain.unity    # Scene chính playable
    │   └── Scripts/
    │       ├── Data/                      # PaintBlockEnums, PaintBlockLevelCatalog (12 Lv)
    │       ├── Core/                      # PaintBlockBoard, PaintBlockManager, ArtFactory, Audio
    │       ├── UI/                        # PaintBlockHUD (Mobile 9:16)
    │       └── Editor/                    # PaintBlockSceneBuilder (1-click setup)
    ├── Packages/
    └── ProjectSettings/
```
