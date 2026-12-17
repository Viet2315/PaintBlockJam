# Game Design Document (GDD) — Paint Block Jam

> **Tài liệu Portfolio vị trí Intern Game Design (Puzzle / Hybrid-Casual)**
> **Sub-genre:** Color Block Jam (Sliding Puzzle) + **Paint Tile Twist (Ô Nhuộm Màu — Luật Cách 2)**
> **Nền tảng mục tiêu:** Mobile Portrait (`9:16`, `1080×1920`, điều khiển 1 tay) — Prototype dựng trên **Unity 6.3 LTS (`6000.3.30f1`)**
> **Thị trường mục tiêu:** Tier-1 (US, Tây Âu, JP, KR — IAP Booster/Fail-Offer) kết hợp thị trường mới nổi (SEA, LATAM, Ấn Độ — IAA Rewarded Video)

---

## 1. Tóm tắt ý tưởng (High-Concept Pitch)

**Paint Block Jam** giữ trọn vòng lặp lõi dễ hiểu trong 3 giây của dòng **Color Block Jam** (trượt khối hình học vào cổng cùng màu ở mép bảng trong giới hạn thời gian), nhưng đưa vào đúng **01 cơ chế biến tấu cốt lõi có chiều sâu mở rộng dài hạn**: **Ô Nhuộm Màu (Paint Tile)** đặt trực tiếp trên sàn bảng chơi.

Thay vì chỉ giải bài toán *dọn đường theo thứ tự* như bản gốc, người chơi phải kết hợp thêm tư duy **định tuyến đổi màu** và **quản lý ngân sách lượt sơn**:

- Dùng Ô Sơn để biến khối không có cổng thành màu có thể thoát.
- Chủ động né Ô Sơn khi một khối to (`2×2`) sẽ bị đổi sang màu chỉ có **Cổng Hẹp 1 ô** (bẫy không gian).
- Với Ô Sơn có giới hạn lượt (`×1`, `×2`), dùng một khối **khác màu** để "hút sạch" ô sơn bẫy, mở hành lang an toàn cho khối lớn đi qua.

---

## 2. Core Loop & Monetization Flowchart

```mermaid
flowchart TD
    A["Chọn màn chơi (Level 1-12+)"] --> B["Quan sát bảng: Khối, Cổng màu, Ô Sơn"]
    B --> C["Kéo trượt khối trên lưới "]
    C --> D{"Khối đi qua Ô Sơn KHÁC MÀU?"}
    D -- "Có" --> E["Đổi màu khối + Trừ 1 lượt nếu là Sơn Có Lượt"]
    D -- "Không (hoặc cùng màu)" --> F["Giữ nguyên màu & KHÔNG trừ lượt sơn"]
    E --> G{"Áp sát Cổng CÙNG MÀU & đủ bề rộng?"}
    F --> G
    G -- "Có" --> H["Khối thoát khỏi bảng + Giảm 1 lớp Băng (❄) ở khối còn lại"]
    G -- "Chưa" --> I{"Còn thời gian?"}
    H --> J{"Còn khối trên bảng?"}
    J -- "Không (Hết khối)" --> K["WIN: Chấm 1-3 Sao + Thưởng Xu -> Mở màn kế"]
    J -- "Còn" --> I
    I -- "Còn" --> C
    I -- "Hết giờ (00:00)" --> L["FAIL OFFER: +20 giây (40 Xu / Xem QC)"]
    L -- "Chấp nhận" --> C
    L -- "Từ chối / Retry" --> A
    C -. "Khi kẹt / gấp" .-> M["Dùng Booster: Undo / Freeze +15s / Hammer (35 Xu)"]
    M -.-> C
```

---

## 3. Bộ luật Gameplay & Lý do Thiết kế (Design Rationale)

### 3.1. Lõi Color Block Jam

1. **Lưới trượt 2D:** Kích thước `4×4` → `6×6` trong 12 màn demo (mở rộng tới `7×8` ở giai đoạn Mid/Late Game).
2. **Hình dạng khối (Polyomino):** `1×1`, `1×2`, `1×3`, `2×2`, và chữ `L` (`3 ô`). Khối không xoay được; chỉ trượt theo 4 hướng và không xuyên qua tường cố định hay khối khác.
3. **Luật Cổng Hẹp (Gate Width Matching):** Một khối chỉ thoát được qua cổng trên cạnh bảng khi:
   - Màu khối **trùng màu cổng**.
   - **Toàn bộ bề rộng mặt tiếp xúc** của khối nằm gọn trong độ dài cổng.
   - *Hệ quả thiết kế:* Cổng rộng `1 ô` chặn được khối `2×2` ngay cả khi cùng màu → tạo ra bài toán né/hút sơn rất tự nhiên (minh họa ở **Level 5**, **Level 7** và **Level 12**).

### 3.2. Vì sao chọn Ô Sơn trên sàn (Cách 2) thay vì Cổng Đổi Màu (Switching Door)?

| Tiêu chí thiết kế                         | Cổng Đổi Màu (Switching Door)                                       | Ô Sơn trên sàn — Luật Cách 2 (Paint Tile)                                                                                             |
| :-------------------------------------------- | :---------------------------------------------------------------------- | :------------------------------------------------------------------------------------------------------------------------------------------- |
| **Vị trí tác động**                | Ở mép bảng (chỉ ảnh hưởng khi thoát cổng)                      | Nằm ngay **giữa không gian di chuyển** trên sàn                                                                                  |
| **Vai trò 2 chiều**                   | Chủ yếu là bộ đếm tuần tự (đổi màu theo lượt)              | Vừa là **công cụ cứu cánh** (đổi màu để thoát), vừa là **vật cản/bẫy** (buộc đi vòng hoặc hút cạn lượt) |
| **Độ đọc thị giác (Readability)** | Khó đoán trước 2–3 bước nếu nhiều cổng cùng xoay vòng màu | Trực quan 100%: nhìn thấy vệt sơn và ký hiệu `∞` / `1` / `2` là hiểu ngay hậu quả trước khi kéo                        |

### 3.3. Quy tắc Chống Exploit cho Ô Sơn Có Lượt (Anti-Exploit Rule)

- **Vấn đề có thể xảy ra nếu làm ngây thơ:** Nếu cứ chạm Ô Sơn `[1]` là trừ lượt bất kể màu khối, người chơi có thể kéo một khối **cùng màu** đi qua đi lại để "xóa gian" ô sơn bẫy mà không tốn công suy nghĩ.
- **Giải pháp chốt trong Luật Cách 2:**
  - **Ô Sơn Vô Hạn (`∞`):** Luôn nhuộm mọi khối khác màu đi qua, không bao giờ biến mất.
  - **Ô Sơn Có Lượt (`1` hoặc `2`):** **CHỈ trừ 1 lượt khi nhuộm một khối KHÁC MÀU.** Khối đã cùng màu đi qua sẽ tiêu tốn **0 lượt** (không thể đứng lắc qua lại để xóa ô sơn). Khi lượt về `0`, ô sơn biến mất thành sàn sạch.
  - *Kết quả:* Ngăn chặn hoàn toàn exploit xóa bẫy rẻ tiền, đồng thời mở ra kỹ thuật chủ đích rất thông minh ở **Level 7** (phải đưa khối Vàng đi qua Ô Sơn Đỏ `[1]` để vừa đổi màu khối Vàng, vừa xóa bẫy cho khối `2×2` Xanh đi qua) và **Level 8** (tính ngân sách đúng 2 lượt sơn).

### 3.4. Các Cơ chế Kết hợp Chéo (Synergy Mechanics)

- **Khối 1 chiều (Arrow Block `↔` / `↕` — mở ở Lv 10):** Chỉ trượt được theo đúng 1 trục ngang hoặc dọc. Khi đặt Ô Sơn trên trục cố định, người chơi không thể "đi vòng" mà bắt buộc phải giải trình tự nhường đường.
- **Khối Đóng Băng (Frozen Ice `❄N` — mở ở Lv 11):** Bị khóa bất động tại chỗ; mỗi lần một khối *khác* thoát khỏi bảng (hoặc bị đập bằng Búa), chỉ số băng giảm đi `1`. Khi về `0`, khối tan băng và di chuyển bình thường.

---

## 4. Chi tiết 12 Level Demo (Đã kiểm chứng 100% bằng A* Solver)

Toàn bộ 12 level trong `PaintBlockLevelCatalog.cs` đã được kiểm chứng tự động bằng thuật toán **A\* Optimal Solver** (`verify_levels.py`) để đảm bảo **0 lỗi chồng ô (overlap)**, **100% có lời giải** và đo chính xác **số bước tối ưu (`Optimal Moves`)** làm mốc chấm 3 sao (`Par = Optimal + 2`).

|      Lv      | Tên màn                   |        Tier        |  Lưới  | Số khối | Ô chiếm (Khối+Tường) | Ô Sơn (Paint Tiles)                          | Cơ chế bổ sung                     | Optimal (A*) | 3★ Par | Thời gian | Mục tiêu thiết kế (Design Lesson)                                                                                     |
| :----------: | :-------------------------- | :----------------: | :------: | :-------: | :-----------------------: | :--------------------------------------------- | :------------------------------------ | :----------: | :-----: | :--------: | :------------------------------------------------------------------------------------------------------------------------ |
| **1** | Làm quen Cổng Màu        |      Tutorial      | `4×4` |     2     |        4 (`25%`)        | —                                             | Lõi                                  | **3** |    5    |    45s    | Onboarding 10 giây: trượt khối vào cổng cùng màu                                                                  |
| **2** | Thứ tự mở đường       |      Tutorial      | `4×4` |     3     |        8 (`50%`)        | —                                             | Lõi + Khối `2×2`                 | **3** |    5    |    50s    | Hiểu tắc nghẽn không gian: giải phóng khối chắn cổng trước                                                     |
| **3** | Khối chữ L & Cất tạm    |       Normal       | `5×5` |     4     |       11 (`44%`)       | —                                             | Khối `L_BL`                        | **7** |    9    |    60s    | Kỹ năng "đỗ tạm" (temporary parking) khối chữ L ở góc trống                                                     |
| **4** | Ô Sơn Vô Hạn (`∞`)   | **Mechanic** | `5×5` |     3     |        6 (`24%`)        | `1× Đỏ (∞)`                              | Giới thiệu Twist                    | **5** |    7    |    60s    | Không có Cổng Vàng → buộc kéo khối Vàng qua Ô Sơn Đỏ để đổi màu                                         |
| **5** | Bẫy Cổng Hẹp & Né Sơn  |       Normal       | `5×5` |     3     |        8 (`32%`)        | `1× Đỏ (∞)`                              | Cổng Đỏ rộng 1 ô                 | **7** |    9    |    65s    | **Lật ngược tư duy:** Khối Xanh `2×2` dính Sơn Đỏ sẽ kẹt (không lọt cổng 1 ô) → phải đi vòng  |
| **6** | Song Sơn Đổi Hướng     |   **Hard**   | `5×5` |     4     |       10 (`40%`)       | `Đỏ (∞)`, `Xanh (∞)`                   | Cổng hẹp + 2 sơn                   | **8** |   10   |    65s    | **Đỉnh khó 1:** Phối hợp 2 ô sơn vô hạn trong không gian kín, tạo điểm kích thích Booster           |
| **7** | Ô Sơn 1 Lần — Hút Bẫy | **Mechanic** | `5×5` |     2     |        9 (`36%`)        | `1× Đỏ (×1)`                             | 3 Tường cố định                  | **5** |    7    |    65s    | Giới thiệu Sơn Có Lượt: cho khối Vàng hút sạch bẫy `[1]` mở đường cho khối `2×2` Xanh                |
| **8** | Ngân Sách 2 Lượt Sơn   |       Normal       | `5×5` |     5     |       12 (`48%`)       | `1× Đỏ (×2)`                             | Luật Cùng màu = 0                  | **9** |   11   |    70s    | 2 khối Xanh lá cần đúng 2 lượt sơn; chứng minh khối Đỏ đi qua Ô Sơn Đỏ không tốn lượt                |
| **9** | Giải tỏa tốc độ        |  **Relief**  | `5×5` |     4     |        8 (`32%`)        | `Đỏ (×2)`, `Xanh (×2)`                 | Bố cục đối xứng                  | **8** |   10   |    55s    | **Màn xả stress (Relief):** Nhịp tay nhanh, thưởng cảm giác thành thạo sau chuỗi màn căng               |
| **10** | Khối 1 Chiều + Sơn       | **Mechanic** | `6×6` |     5     |       12 (`33%`)       | `Đỏ (×1)`, `Xanh (∞)`                  | 3 Khối `↔/↕`                     | **5** |    7    |    70s    | Mở rộng lưới `6×6`, giới thiệu khóa trục kết hợp bắt buộc trượt qua ô sơn                              |
| **11** | Khối Băng & Phá Khóa    |   **Hard**   | `6×6` |     6     |       14 (`39%`)       | `Xanh (×2)`, `Vàng (∞)`                 | 1 Khối Băng `❄2`                 | **10** |   12   |    80s    | **Đỉnh khó 2:** Phải thoát 2 khối trước để giải phóng khối `2×2` đóng băng bị chặn giữa bảng |
| **12** | BOSS — Tổng Hợp Cơ Chế |   **Boss**   | `6×6` |     6     |       17 (`47%`)       | `Đỏ (×2)`, `Xanh (∞)`, `Vàng (×1)` | 3 Tường, 2 Arrow, 2 Ice, Cổng hẹp | **9** |   11   |    85s    | **Cao trào cuối demo:** Hội tụ toàn bộ cơ chế, dùng hết Sơn Đỏ [2] để mở đường cho khối 1 chiều ngang thoát Cổng Hẹp |

---

## 5. Roadmap Mở Rộng 300+ Level (Live-Ops Content Plan)

Để phục vụ vận hành thương mại dài hạn tại studio (vòng đời 300–500+ level), nội dung được chia làm **4 Giai đoạn**, tuân thủ nhịp độ răng cưa (**Sawtooth Pacing**):

- Cứ mỗi **5–10 level** đặt 1 màn **Hard / Super Hard** (vị trí monetize chính qua Fail Offer & Booster).
- Ngay sau màn Hard đặt 1 màn **Relief** (dễ hơn, đối xứng, hiệu ứng thoát liên hoàn) để giữ Retention D1/D7 và tránh người chơi bỏ game vì nản.
- Cứ mỗi **15–25 level** giới thiệu 1 cơ chế mới hoặc biến thể tổ hợp mới, kèm 1 màn hướng dẫn an toàn (Mechanic Intro).

| Giai đoạn                            | Khoảng Level |    Lưới chuẩn    | Cơ chế mở khóa / Trọng tâm                                                                               | Win Rate mục tiêu (Lần đầu) | Tỉ lệ kích Fail Offer |
| :------------------------------------- | :------------: | :------------------: | :------------------------------------------------------------------------------------------------------------- | :------------------------------: | :----------------------: |
| **Phase 1: Core Onboarding**     |   Lv 1 – 10   | `4×4` → `5×5` | Lõi Color Block Jam, Khối `2×2`, Khối chữ `L`, làm quen Cổng Hẹp                                   |          `88% – 95%`          |         `< 5%`         |
| **Phase 2: Infinite Paint Era**  |  Lv 11 – 35  |       `5×5`       | Ô Sơn Vô Hạn (`∞`), Bẫy Cổng Hẹp, Song Sơn đổi hướng, Tường cố định                        |          `65% – 78%`          |      `10% – 15%`      |
| **Phase 3: Resource Paint Era**  |  Lv 36 – 90  | `5×5` → `6×6` | Ô Sơn Có Lượt (`×1`, `×2`, `×3`), luật chống exploit, Hút bẫy mở đường, Ngân sách màu |          `50% – 65%`          |      `18% – 25%`      |
| **Phase 4A: Axis & Freeze**      |  Lv 91 – 160  |       `6×6`       | Khối 1 chiều (`↔/↕`), Khối Băng (`❄2`, `❄3`), kết hợp chuỗi 2–3 Ô Sơn                      |          `42% – 55%`          |      `25% – 32%`      |
| **Phase 4B: Multi-Layer & Keys** | Lv 161 – 240 | `6×6` → `6×7` | Khối 2 lớp màu (bóc vỏ ngoài còn lõi trong), Khối Chìa Khóa mở Cổng Khóa, Băng chuyền 1 ô     |          `38% – 50%`          |      `28% – 35%`      |
| **Phase 4C: Mastery & Live-Ops** | Lv 241 – 320+ | `6×7` → `7×7` | Ô Sơn Đổi Màu theo chu kỳ (Cycle Paint), Boss 2 pha, Weekly Challenge / Event tái sử dụng bộ luật   |          `35% – 48%`          |      `30% – 38%`      |

*(Ghi chú cho bản Demo 12 Level: Bản prototype nén đại diện của cả 4 giai đoạn vào 12 màn cô đọng — Lv 1–3 đại diện Phase 1, Lv 4–6 đại diện Phase 2, Lv 7–9 đại diện Phase 3, Lv 10–12 đại diện Phase 4A — để nhà tuyển dụng có thể trải nghiệm trọn vẹn đường cong thiết kế chỉ trong 5–7 phút.)*

---

## 6. Kinh tế (Economy), Booster & Điểm Monetize

### 6.1. Nguồn Xu (Coin Sources) & Điểm Tiêu Xu (Coin Sinks)

- **Tài nguyên khởi đầu:** `150 Xu`, `3 Undo`, `2 Freeze`, `1 Hammer`.
- **Thưởng thắng màn:** `25 + (Số Sao × 10) + Thưởng Tier` (`Hard +15 Xu`, `Boss +40 Xu`).
  - Màn thường đạt 3★ = `55 Xu`; Màn Hard 3★ = `70 Xu`; Màn Boss 3★ = `95 Xu`.
- **Booster Refill:** `35 Xu / lần` (khi hết lượt miễn phí trong túi).
- **Fail Offer (khi hết giờ `00:00`):** **`+20 giây` giá `40 Xu`** (trong bản thương mại ghép song song nút `40 Xu` hoặc `Xem Rewarded Video`).

### 6.2. Vai trò từng Booster trong Paint Block Jam

1. **Undo (`Z`):** Khôi phục toàn bộ trạng thái bàn chơi trước nước đi gần nhất — bao gồm cả **màu cũ của khối** và **số lượt còn lại của Ô Sơn**. Giải quyết nỗi sợ "lỡ tay dính sơn nhầm".
2. **Freeze (`+15s`):** Đóng băng đồng hồ đếm ngược 15 giây. Phù hợp nhất với người chơi đang cần dừng lại đọc chuỗi thứ tự ở các màn Hard/Boss.
3. **Hammer (Búa):** Chọn và đập vỡ 1 khối bất kỳ (kể cả khối đang đóng băng) mà không cần kéo qua cổng; đồng thời kích hoạt làm tan 1 lớp băng cho các khối khác. Là Booster giá trị cao nhất để vượt nút thắt không gian.

---

## 7. Quy trình Kiểm chứng & Công cụ Hỗ trợ (QA Tooling)

- **Level Solver tự động:** Dùng thuật toán A* (`h = số khối còn lại`) kiểm tra mọi level trước khi đưa vào `PaintBlockLevelCatalog.cs`, xuất ra:
  1. Kiểm tra hợp lệ hình học (không chồng khối, không đè tường, không tràn biên).
  2. Xác nhận `Solvable = True` và đường đi ngắn nhất (`Optimal Moves`).
- **Tài liệu đi kèm trong thư mục Portfolio:**
  - `PaintBlockJam_Level_Balancing.xlsx` — Bảng tính Balancing 12 Level (có công thức tính Occupancy %, Sec/Move, Difficulty Index, biểu đồ đường cong độ khó, Roadmap 300+ Level và bảng Economy).
  - `PaintBlockJamUnity/` — Dự án Unity 6.3 LTS chạy độc lập, không cần tải package ngoài, dựng Scene 1-click.
