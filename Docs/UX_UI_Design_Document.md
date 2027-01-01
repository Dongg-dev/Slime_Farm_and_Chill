# Tài liệu Thiết kế UX/UI — *Slime Farm & Chill*
> **Phiên bản:** 1.0 • **Định hướng:** Cozy Farming & Procedural Island (*Petit Planet* × *Animal Crossing* × *Stardew Valley*)  
> **Nền tảng mục tiêu:** PC (16:9 chuẩn `1920×1080`, hỗ trợ scale `1280×720` → `3840×2160`) • **Engine:** Unity 6 (uGUI + TextMeshPro)

---

## 1. Tầm nhìn Thẩm mỹ & Nguyên tắc UX

### 1.1. Định hướng Nghệ thuật (Art Direction)
- **Từ khóa cảm xúc:** *Ấm áp (Cozy) • Mềm mại (Soft Rounded) • Sổ tay thủ công (Storybook) • Huyền ảo Biển Sao (Starlight Whimsy)*.
- **Hai tông giao diện hài hòa theo ngữ cảnh:**
  1. **Tông Sổ Tay Ấm (Warm Parchment & Soft Wood):** Dùng cho HUD Nông trại, Balo, Cửa hàng, Chế tạo, Nấu ăn, Nhật ký, Hội thoại Cư dân — cảm giác gần gũi, dễ đọc cả ban ngày nắng gắt lẫn chiều hoàng hôn.
  2. **Tông Kính Biển Sao (Starlight Frosted Glass):** Dùng cho Main Menu, Tạo Đảo Mới, Du Hành Biển Sao (`StarseaVoyageUI`), Bản Đồ Toàn Cảnh và Chiêu Mộ Cư Dân — tạo cảm giác phiêu lưu giữa bầu trời sao kiểu *Petit Planet*.

### 1.2. 4 Nguyên tắc UX Cốt lõi
1. **HUD thoáng, ưu tiên cảnh quan 3D:** Toàn bộ HUD gameplay chỉ chiếm `< 14%` diện tích màn hình, dồn gọn vào 4 góc & cạnh đáy, chừa trọn vùng trung tâm để ngắm hòn đảo, bãi cát vàng và đàn Slime.
2. **Nhất quán phím tắt & luồng thoát:** Mọi cửa sổ modal đều đóng được bằng **`ESC`** hoặc bấm lại chính phím mở nó (`I`/`Tab`, `J`, `M`), tự động khóa camera xoay và hiện con trỏ chuột thông qua `GameStateManager`.
3. **Thông tin trực quan không cần đọc nhiều:** Dùng màu viền, icon nhỏ (badge đột biến, cân nặng cá `kg`, cấp rèn `+3`, tim hồng) để người chơi nhận biết giá trị vật phẩm trong `0.5 giây`.
4. **Phản hồi xúc giác ấm áp (Cozy Juice):** Mọi thao tác bấm, thu hoạch, mua bán, mời cư dân đều có animation nảy nhẹ (`scale 1.0 → 1.06 → 1.0`) kết hợp âm thanh SFX riêng (`UIClick`, `UIOpen`, `CoinGain`, `MutationSparkle`).

---

## 2. Hệ thống Thiết kế (Design System)

### 2.1. Bảng Màu Chuẩn (Color Palette)

| Nhóm | Tên Token | Mã Hex | Công dụng chính |
| :--- | :--- | :--- | :--- |
| **Brand / CTA** | `Meadow Green` | `#2FA674` | Nút hành động chính (Xác nhận, Vào đảo, Mời cư dân, Mua) |
| **Brand / Accent** | `Sunset Honey` | `#FFD966` | Tiêu đề nổi bật, Vàng (Gold), ngôi sao thành tựu, badge Hiếm |
| **Brand / Starlight** | `Starsea Cyan` | `#66E0F5` | Tiêu đề Du hành Biển Sao, viền chọn đảo, nút Tạo Đảo Mới |
| **Surface (Cozy)** | `Warm Cream` | `#FBF4E4` | Nền thẻ sáng / trang sổ tay (Nhật ký, Hội thoại, Cửa hàng) |
| **Surface (Cozy)** | `Oak Border` | `#8C5A3C` | Viền gỗ bo tròn, khung tiêu đề, đường kẻ phân cách |
| **Surface (Glass)** | `Deep Night Slate` | `#162030` (95%) | Nền panel Kính Biển Sao (Main Menu, Pause, Starsea, Map) |
| **Surface (Card)** | `Muted Navy Card` | `#212D40` (92%) | Thẻ danh sách (Slot lưu, công thức, danh sách đảo hoang) |
| **Text** | `Espresso Ink` | `#3A2618` | Chữ chính trên nền sáng `Warm Cream` |
| **Text** | `Starlight White` | `#F4F8FC` | Chữ chính trên nền tối `Deep Night Slate` |
| **Text** | `Soft Mist` | `#A9BBD0` | Chữ phụ, mô tả, chỉ dẫn phím tắt trên nền tối |
| **Semantic** | `Berry Red` | `#D94B4B` | Thanh HP, nút Đóng / Xóa / Thoát, cảnh báo hết thể lực |
| **Semantic** | `Lime Energy` | `#52C95E` | Thanh Stamina, trạng thái đã hoàn thành nhiệm vụ |
| **Semantic** | `Mythic Violet` | `#B266FF` | Quặng Mythril, Đột biến Huyền Thoại, Sinh vật Ánh Sao |

#### Màu đại diện 4 Quần Xã Đảo (Biome Badges)
- **Thảo Nguyên (`Meadow`):** `#4CAF50` (Lá non) • Nền thẻ `#1B3B2B`
- **Nhiệt Đới (`Tropical`):** `#26C6DA` (Biển ngọc) • Nền thẻ `#173842`
- **Pha Lê (`Crystal`):** `#AB47BC` (Thạch anh tím) • Nền thẻ `#2C1D3D`
- **Băng Tuyết (`Frost`):** `#81D4FA` (Băng tuyết) • Nền thẻ `#1C3144`

### 2.2. Typography (Hỗ trợ 100% Tiếng Việt có dấu)

> [!TIP]
> **Cặp Font đề xuất (miễn phí thương mại trên Google Fonts, hỗ trợ tiếng Việt đầy đủ):**
> - **Tiêu đề & Số HUD:** `Fredoka` (SemiBold / Bold) hoặc `Quicksand` (Bold) — tròn trịa, đáng yêu, cực hợp vibe *Petit Planet*.
> - **Nội dung dài, mô tả, hội thoại:** `Be Vietnam Pro` hoặc `Nunito` (Medium / SemiBold / Bold) — dấu tiếng Việt cực nét ở cỡ nhỏ `16–20px`.

| Cấp độ | Cỡ chữ (ở `1920×1080`) | Weight | Ứng dụng |
| :--- | :---: | :---: | :--- |
| **Display Title** | `46–54 px` | Bold | Logo Main Menu, Banner Lễ Hội |
| **Panel Header (H1)** | `28–32 px` | Bold | Tiêu đề cửa sổ (Du Hành Biển Sao, Nhật Ký, Bản Đồ) |
| **Section Title (H2)** | `22–24 px` | Bold | Tên NPC, tên Tab, tên vật phẩm trong Tooltip |
| **Body / Dialogue** | `18–20 px` | Medium / Regular | Hội thoại cư dân, mô tả nhiệm vụ, mô tả quần xã |
| **Button Label** | `19–21 px` | Bold | Chữ trên mọi nút bấm |
| **HUD / Badge / Caption** | `14–16 px` | SemiBold | Số lượng stack (`x20`), tọa độ minimap, phím tắt `[F]` |

- **Quy tắc đọc rõ trên nền 3D:** Mọi chữ đặt trực tiếp trên cảnh game (không có nền thẻ) bắt buộc dùng `TMP Underlay` (đổ bóng đen mềm alpha `65%`, offset `(0, -1.5)`) hoặc `Outline` dày `0.15`.

### 2.3. Lưới Khoảng Cách & Bo Góc (Spacing & Radius)
- **Hệ lưới chuẩn:** Bội số `8px` (`8 / 12 / 16 / 24 / 32 px`).
- **Safe Area HUD:** Cách đều 4 mép màn hình tối thiểu `24px`.
- **Bo góc (Border Radius):**
  - Cửa sổ lớn (Modal Card): `24px` (viền `3px`)
  - Thẻ danh sách / Khung hội thoại: `16px`
  - Nút bấm & Ô vật phẩm (Slot): `12px`
  - Pill / Badge / Thanh HP-Stamina: `999px` (bo tròn hoàn toàn hai đầu)

### 2.4. Thư viện Component Chuẩn (UI Kit)
1. **Button 4 trạng thái:** `Normal` → `Hover` (sáng +10%, scale `1.03`) → `Pressed` (tối -8%, scale `0.97`, dịch xuống `2px`) → `Disabled` (độ bão hòa `20%`, alpha `55%`).
2. **Item Slot (`84×84 px` cho Hotbar, `76×76 px` cho Balo/Rương):**
   - Nền ô tối/kem mờ + viền gỗ hoặc viền chọn vàng dày `4px` (ô đang cầm).
   - **Góc trên-trái:** Phím số `1–9` (Hotbar) hoặc cấp cường hóa `+3` (đồ rèn).
   - **Góc trên-phải:** Chấm màu Đột biến (Vàng / Tím / Cầu vồng) hoặc ngôi sao chất lượng.
   - **Góc dưới-phải:** Số lượng stack (`x20`) có bóng đổ đậm.
   - **Góc dưới-trái:** Cân nặng cá (`2.4kg`) nếu là cá câu được.
3. **World-Space Interaction Pill:** Khung thuốc con nhộng nổi phía trên NPC / vật tương tác (`[F] Mua/Bán | [T] Trò chuyện`), luôn xoay về camera (`billboard`), tự ẩn ngay khi `GameStateManager.GameplayBlocked == true`.

---

## 3. Kiến trúc Luồng Màn hình & Trạng thái

```mermaid
flowchart TD
    MM["MainMenu Scene\n(MainMenuController)"] --> NEW["Tạo Đảo Ngẫu Nhiên Mới\n(Tên • Seed • 4 Quần Xã)"]
    MM --> LOAD["Tải Bản Lưu\n(Autosave + 3 Slot)"]
    MM --> SET1["Cài Đặt Hệ Thống"]
    NEW --> HUD["Gameplay HUD\n(ProceduralIsland.unity)"]
    LOAD --> HUD

    HUD -->|"ESC"| PAUSE["Pause & Cài Đặt\n(PauseSettingsUI)"]
    HUD -->|"I / Tab"| INV["Balo & Trang Bị\n(InventoryUIController)"]
    HUD -->|"J"| JRN["Nhật Ký 3 Tab\n(JournalUIController)"]
    HUD -->|"M"| MAP["Bản Đồ Đảo 420m\n(WorldMapUIController)"]
    HUD -->|"Ngủ / 23:50 / HP=0"| SUM["Tổng Kết Cuối Ngày\n(DaySummaryUI)"]

    HUD -->|"F gần Quầy Cư Dân"| SHOP["Cửa Hàng Mua/Bán\n(ShopUIController)"]
    HUD -->|"T gần Cư Dân"| DLG["Hội Thoại & 10 Tim\n(DialogueUIController)"]
    HUD -->|"F gần Bàn / Lò / Đe / Bếp"| CRAFT["Chế Tạo • Lò Nung • Rèn • Bếp\n(Crafting / Forge / Blacksmith / Cooking)"]
    HUD -->|"F gần Trạm Slime"| SLIME["Quản Lý Đàn Slime\n(SlimeRanchUIController)"]
    HUD -->|"F gần Thuyền Sao"| VOY["Du Hành Biển Sao\n(StarseaVoyageUI)"]

    VOY -->|"Ra khơi"| WILD["Tiểu Đảo Hoang\n(+ WildIsletBanner)"]
    WILD -->|"F gần Lửa Trại Cư Dân"| REC["Mời Cư Dân Về Đảo\n(SettlerRecruitUI)"]
    WILD -->|"F gần Thuyền Sao"| HUD
```

### Quy ước Phím tắt Chuẩn (Controls Cheat-Sheet)
| Phím | Chức năng |
| :--- | :--- |
| `W A S D` + `Shift` / `Space` | Di chuyển / Chạy nhanh / Nhảy |
| `Chuột trái` / `Chuột phải` | Dùng công cụ (Cuốc, Tưới, Chặt, Đập quặng, Câu cá) / Gieo hạt, ăn, tương tác phụ |
| `1–9` hoặc `Cuộn chuột` | Chọn ô trên Hotbar |
| `F` | Tương tác chính (Mở Shop, Lên Thuyền Sao, Mời Cư Dân Đảo Hoang, Rương, Bếp, Rèn, Trạm Slime, Ngủ) |
| `T` | Trò chuyện & Tặng quà lên Tim với Cư Dân trên Đảo Nhà |
| `I` hoặc `Tab` | Mở / Đóng Balo & 4 Ô Trang bị |
| `J` | Mở / Đóng Nhật Ký (Nhiệm vụ / 5 Kỹ năng / Bách khoa Toàn thư) |
| `M` | Mở / Đóng Bản Đồ Toàn Cảnh + Dịch chuyển nhanh về Nhà |
| `F5` / `F9` | Lưu nhanh / Tải nhanh ô đang chọn |
| `ESC` | Đóng cửa sổ đang mở; nếu không có cửa sổ nào thì mở Menu Tạm Dừng |

---

## 4. Thiết kế Chi tiết Từng Màn hình & Wireframe

### 4.1. Gameplay HUD (`1920×1080` Safe Area)

```text
+-----------------------------------------------------------------------------------+
| [Mùa Xuân • Ngày 1]            [★ ĐANG THÁM HIỂM TIỂU ĐẢO HOANG]  [NHIỆM VỤ (J)]  |
| [07:30  ☀ Nắng | Mai: Mưa]       (Banner chỉ hiện khi ở Đảo      • Mầm Xanh (1/3) |
| [🪙 1,250 G]  [Buff Icons]        Hoang hoặc có Lễ Hội)            Dùng cuốc...   |
|                                                                                   |
|                                                                                   |
|                             [ KHU VỰC NHÌN 3D RỘNG RÃI ]                          |
|                                 (World-Space Prompt:                              |
|                              [F] Mua/Bán | [T] Trò chuyện)                        |
|                                                                                   |
| [+2 Quặng Đồng] (Toast rơi lên)                                                   |
| [♥ HP      100/100 ]                                              +-------------+ |
| [⚡ Stamina  82/100]      [1][2][3][4][5][6][7][8][9]             |  MINIMAP    | |
|                            └──── Hotbar 9 ô ────┘                 | [M] (12,-4) | |
+-----------------------------------------------------------------------------------+
```

- **Góc Trên-Trái (Cụm Thời gian & Tài chính — `280×150 px`):**
  - Thẻ bo tròn `16px`, hiển thị **Mùa + Ngày**, **Đồng hồ `HH:MM`**, icon **Thời tiết hôm nay** + dòng nhỏ dự báo **Ngày mai** (giúp người chơi lên kế hoạch tưới cây).
  - Thanh ví **Vàng (`G`)** tách nhẹ bên dưới với icon đồng xu vàng xoay nhẹ khi cộng/trừ tiền.
  - Dải `BuffHUDUI` xếp ngang ngay dưới ví tiền (icon đồ ăn đang có hiệu lực + vòng đếm ngược thời gian).
- **Góc Trên-Phải (Theo dõi Nhiệm vụ — `310×110 px`):**
  - Chỉ hiển thị **1 nhiệm vụ ưu tiên đang hoạt động**, tên đậm + tiến độ `(x/y)` + 1 dòng hướng dẫn ngắn gọn. Tự ẩn gọn khi đã hoàn thành hết.
- **Góc Dưới-Trái (Sinh tồn & Nhặt đồ — `260×90 px`):**
  - 2 thanh bo tròn hai đầu: **Stamina (Xanh lá)** phía trên, **HP (Đỏ berry)** phía dưới. Khi `< 20%`, thanh nhấp nháy nhịp tim nhẹ để cảnh báo trước khi ngất xỉu.
  - `PickupNotificationUI` nổi trượt lên ngay phía trên thanh Stamina (tối đa 4 dòng, tự mờ sau `2.5s`).
- **Giữa-Đáy (Hotbar 9 ô):**
  - 9 ô vuông `84×84 px`, khoảng cách `8px`, viền vàng phát sáng trên ô đang chọn.
  - Phía trên thanh Hotbar hiện tên vật phẩm đang cầm trong `1.5s` mỗi khi đổi slot (kèm tag `1×3` / `3×3` nếu cầm Cuốc/Bình tưới đã nâng bậc Hybrid!).
- **Góc Dưới-Phải (Minimap Radar — `185×185 px`):**
  - Khung vuông bo tròn `20px` (hoặc hình tròn la bàn), chấm màu theo loại mốc (Nhà: Vàng, Cư dân: Xanh ngọc, Bãi biển/Cầu cảng: Xanh dương), mũi tên trắng xoay theo hướng nhìn của người chơi + dòng `[M] Bản đồ (X, Z)`.

---

### 4.2. Nhóm Màn hình Khởi động & Hệ thống

#### A. Main Menu (`MainMenuController`)
- **Nền:** Cảnh 3D nhẹ (hoặc artwork hòn đảo nổi xoay chậm dưới bầu trời hoàng hôn Biển Sao) thay cho nền màu phẳng.
- **Bố cục:** Card lệch trái hoặc căn giữa `540×680 px`:
  - Logo **SLIME FARM & CHILL** + slogan *"Mỗi Người Một Hòn Đảo • Địa Hình & Sinh Vật Ngẫu Nhiên"*.
  - Nút lớn nổi bật nhất: **TIẾP TỤC CHƠI** (kèm dòng phụ: `Đảo Slime Xanh • Ngày 4 • 1,250 G`, ẩn/mờ nếu chưa có save).
  - Nút chính thứ 2 (xanh Biển Sao): **★ TẠO ĐẢO NGẪU NHIÊN MỚI**.
  - Các nút phụ gọn hơn: *Chơi Map Gốc*, *Tải Bản Lưu*, *Cài Đặt*, *Thoát Game*.

#### B. Màn hình Tạo Đảo Mới (`CreateIslandPanel` — `860×640 px`)
- **Hàng 1:** Ô nhập **Tên Hòn Đảo** (`TMP_InputField` bo tròn, nút gợi ý tên nhanh).
- **Hàng 2:** Ô nhập **Mã Seed** + nút xúc xắc **Ngẫu Nhiên**.
- **Hàng 3 (Điểm nhấn visual):** 4 thẻ lớn chọn **Quần Xã Khởi Đầu** (có hình minh họa thu nhỏ + màu chủ đạo riêng):
  - *Thảo Nguyên* (Cân bằng, hoa mật ong, bãi cát vàng)
  - *Nhiệt Đới* (Rừng dừa, nhiều ngọc trai/sò, Slime San Hô)
  - *Pha Lê* (Giàu mỏ quặng Bạc/Mythril mặt đất, tinh thể phát sáng)
  - *Băng Tuyết* (Cực quang đêm, Slime Băng Tinh, Quả Sao)
- **Hàng 4:** Khung mô tả chi tiết tài nguyên & sinh vật đặc trưng của quần xã đang chọn.
- **Đáy:** Nút **Quay Lại** + nút CTA lớn **KHỞI TẠO & VÀO ĐẢO NGAY!**.

#### C. Pause & Cài Đặt (`PauseSettingsUI` — `680×580 px`)
- Chia 2 chế độ chuyển đổi mượt trong 1 khung:
  - **Pause Menu:** Tiếp tục, Lưu Game (mở danh sách 3 Slot có thông tin ngày/vàng/tên đảo), Tải Game, Cài Đặt, Về Main Menu.
  - **Settings:** 4 thanh trượt âm lượng (`Tổng`, `BGM`, `SFX`, `Môi trường Mưa/Gió`), nút đổi Đồ họa (`Low / Medium / High`), công tắc Fullscreen.

#### D. Tổng Kết Cuối Ngày (`DaySummaryUI` — `700×520 px`)
- Hiện nền hoàng hôn/trăng sao êm dịu khi đi ngủ (hoặc khi ngất vì 23:50 / HP=0 sẽ có badge cảnh báo vàng phía trên).
- Bảng liệt kê từng dòng với số chạy tăng dần (*rolling counter*):
  - Nông sản thu hoạch • Vàng kiếm được • Tiền chi tiêu • **Tổng Lợi Nhuận Ngày** (cỡ chữ lớn màu Vàng Honey).
  - Dự báo thời tiết sáng mai + thông báo nếu ngày mai có **Lễ Hội Mùa**.
- Nút CTA: **Bắt Đầu Ngày Mới ▶**.

---

### 4.3. Nhóm Màn hình Đặc trưng *Petit Planet*

#### A. Du Hành Biển Sao (`StarseaVoyageUI` — `960×620 px`)
- Mở khi nhấn **`[F]`** tại Con Thuyền Sao neo bên Cầu Cảng.
- **Phần đầu:** Tiêu đề *DU HÀNH BIỂN SAO* + dòng trạng thái vị trí hiện tại (*Đang ở Đảo Nhà* hoặc *Đang ở Tiểu Đảo Hoang*).
- **Danh sách 3 Thẻ Tiểu Đảo Hoang (`3 hàng ngang`, mỗi hàng `96px`):**
  - Trái: Icon hành tinh mini theo màu Quần Xã + Tên đảo (VD: *Tiểu Đảo Thạch Anh Đêm*) + Seed.
  - Giữa: Tag tài nguyên nổi bật (*Giàu Mythril • Slime Ánh Sao • Có Rương Kho Báu & Cư Dân Cắm Trại*).
  - Phải: Nút **Ra Khơi ▶**.
- **Đáy:** Nút **Dò Tìm 3 Đảo Mới** (trái) + Nút nổi bật màu xanh ngọc **★ Quay Về Đảo Nhà (Giữ Nguyên Toàn Bộ Đồ)** (chỉ bật khi đang ở Đảo Hoang).

#### B. Gặp Gỡ & Chiêu Mộ Cư Dân Đảo Hoang (`SettlerRecruitUI` — `780×500 px`)
- Mở khi nhấn **`[F]`** tại trại lửa trên Tiểu Đảo Hoang.
- **Header:** Khung chân dung tròn (avatar 2D/3D render) + Tên cư dân (VD: *Chú Tám Làng Chài*) + Tag nghề nghiệp (*Quầy Ngư Dân & Đặc Sản Biển*).
- **Khung Hội Thoại:** Hộp bo tròn có mũi tên trỏ về avatar, hiển thị lời chào cá tính của nhân vật.
- **Hộp Quyền Lợi Nổi Bật (Nền xanh ngọc viền sáng):**
  - Hiển thị rõ 2 lợi ích: **Gian hàng họ sẽ mở trên Đảo Nhà** + **Quà làm việc họ gửi tặng mỗi sáng** (kèm icon vật phẩm tặng, VD: `2× Cá tươi`, `4× Gỗ`, `1× Phân Đột Biến`).
- **Đáy:** Nút lớn **★ Mời về sống & làm việc tại Đảo Nhà** (đổi sang trạng thái `✓ Đã mời về Đảo Nhà!` sau khi bấm) + nút **Để sau [ESC]**.

---

### 4.4. Nhóm Màn hình Nông trại, Kinh tế & Đời sống

| Màn hình | Script Unity | Kích thước đề xuất | Bố cục UX cốt lõi |
| :--- | :--- | :---: | :--- |
| **Balo & Trang Bị** | `InventoryUIController` | `920×600 px` | Chia 2 cột: **Trái** = Mô hình/Silhouette nhân vật + 4 ô Equipment (Mũ, Áo, Quần, Phụ kiện) + chỉ số cộng thêm; **Phải** = Grid túi đồ + Tooltip nổi bên cạnh hiện đủ tên, giá bán, chỉ số đột biến/rèn/cá. |
| **Rương Chứa Đồ** | `ChestUIController` | `960×580 px` | Chia 2 cột đối xứng: **Rương (Trái)** ↔ **Túi đồ (Phải)**, hỗ trợ click chuyển nhanh 1 chạm + nút "Sắp xếp gọn". |
| **Cửa Hàng Mua/Bán** | `ShopUIController` | `940×620 px` | Top Bar hiện tên quầy + Ví Vàng + 2 Tab **Mua Hàng / Bán Đồ**; mỗi dòng có Icon + Tên + Giá + nút chọn số lượng (`×1`, `×5`, `Tất cả`). |
| **Chế Tạo / Nung / Nấu Ăn** | `CraftingUI`, `ForgeUI`, `CookingUI` | `960×600 px` | Layout Master-Detail: **Trái (40%)** danh sách công thức có dấu chấm xanh nếu đủ nguyên liệu; **Phải (60%)** chi tiết thành phẩm + danh sách nguyên liệu (`có / cần`, đỏ nếu thiếu) + nút chế tạo. |
| **Xưởng Đe Rèn** | `BlacksmithUIController` | `920×600 px` | Chọn Khuôn + Quặng để xem bậc phẩm chất dự kiến; khi vào Minigame gõ búa, ẩn toàn bộ modal và chỉ giữ thanh căn nhịp (*Timing Bar*) cỡ lớn đặt ở `30%` từ đáy màn hình. |
| **Nhật Ký 3 Tab (`J`)** | `JournalUIController` | `1040×660 px` | 3 Tab Pill trên cùng: **(1) Nhiệm Vụ** (Active + Đã xong), **(2) 5 Kỹ Năng** (Thanh EXP + Lv + Perk thực tế + hiển thị rõ bậc Cuốc/Tưới Hybrid `1×1 / 1×3 / 3×3`), **(3) Bách Khoa** (Lưới icon đã khám phá / bóng đen chưa biết + thanh mốc thưởng `25/50/75/100%`). |
| **Trạm Nuôi Slime** | `SlimeRanchUIController` | `920×600 px` | Trên: Sức chứa chuồng (`3 / 6 Slime`) + nút **Mở rộng chuồng (Gỗ + Đá + Nhựa Slime)**; Dưới: Danh sách thẻ từng Slime (màu, tên, thanh Tim, nút Cho ăn/Vuốt ve, nút Thuần hóa Slime mới). |
| **Hội Thoại Cư Dân (`T`)** | `DialogueUIController` | `840×310 px` (neo cạnh đáy) | Phong cách Visual Novel ấm áp neo dưới màn hình để vẫn thấy cư dân đứng trước mặt: Tên + hàng **10 trái tim** (đầy/rỗng) + lời thoại + 2 nút: **Trò chuyện** & **Tặng món đang cầm**. |
| **Bản Đồ Toàn Cảnh (`M`)** | `WorldMapUIController` | `980×680 px` | **Trái (65%)**: Bản đồ đảo `420m` bo khung la bàn có đủ icon Nhà, các Quầy Cư Dân, Cầu Cảng Biển Sao, Trại Cư Dân Đảo Hoang; **Phải (35%)**: Chú thích biểu tượng + Tên đảo/Quần xã/Seed + nút **Dịch Chuyển Nhanh Về Nhà (-5 Stamina)**. |

---

## 5. Motion, Animation & Audio Feedback

| Sự kiện UI | Animation (DOTween / Coroutine) | Thời lượng | Âm thanh (`SoundId`) |
| :--- | :--- | :---: | :--- |
| Mở Modal bất kỳ | Alpha `0 → 1`, Scale `0.92 → 1.0` (`EaseOutBack`) | `0.18s` | `UIOpen` |
| Đóng Modal | Alpha `1 → 0`, Scale `1.0 → 0.94` (`EaseInQuad`) | `0.12s` | `UIClose` |
| Hover nút / Slot | Scale `1.0 → 1.04`, viền sáng lên | `0.10s` | `UIHover` |
| Bấm nút | Scale `1.04 → 0.96 → 1.0` | `0.10s` | `UIClick` |
| Cộng tiền / Bán hàng | Số vàng nhảy nảy (`punch scale 1.18`) + chữ `+50G` bay lên | `0.30s` | `CoinGain` |
| Lên cấp Kỹ năng / Mời cư dân / Rơi Mythril | Banner trượt từ trên xuống + tia sao nhấp nháy nhẹ | `0.35s` | `MutationSparkle` |
| Lỗi (thiếu tiền, thiếu nguyên liệu, hết Stamina) | Rung ngang `±6px` (`shake`) + viền chớp đỏ | `0.22s` | `ErrorWarning` |

---

## 6. Hướng dẫn Xuất Asset & Triển khai vào Unity 6

### 6.1. Checklist Asset Đồ họa Cần Tạo (2D Sprites — PNG nền trong suốt)
1. **Khung 9-Slice (`256×256 px`, border `48px`):**
   - `UI_Panel_Parchment.png` (khung sổ tay kem viền gỗ)
   - `UI_Panel_StarlightGlass.png` (khung kính mờ viền xanh sao)
   - `UI_Card_Inner.png` (thẻ con bên trong danh sách)
   - `UI_Slot_Normal.png` & `UI_Slot_Selected.png` (ô vật phẩm)
   - `UI_Btn_Green.png`, `UI_Btn_Blue.png`, `UI_Btn_Red.png`, `UI_Btn_Neutral.png` (4 màu nút chuẩn)
   - `UI_Bar_Track.png` & `UI_Bar_Fill.png` (thanh HP / Stamina / EXP)
2. **Bộ Icon Hệ thống (`128×128 px`):**
   - Thời tiết (Nắng, Mưa, Bão, Tuyết) • 4 Mùa (Xuân, Hạ, Thu, Đông)
   - Đồng xu Vàng, Tim đỏ / Tim rỗng, Tia sét Stamina, Ngôi sao Biển Sao, La bàn, Khóa, Xúc xắc Seed
   - 5 Icon Kỹ năng (Nông nghiệp, Câu cá, Rèn đúc, Chiến đấu, Thu lượm)
   - 4 Huy hiệu Quần Xã (Thảo Nguyên, Nhiệt Đới, Pha Lê, Băng Tuyết)
   - 6 Chân dung Cư Dân (Bác Hai, Cô Mai, Chú Tám, Bác Ba, Bé Na, Anh Hùng)
3. **Bộ Icon Vật phẩm (`128×128 px`):** Đồng bộ theo `GameAssetRegistry` (Hạt giống, Nông sản, Trái cây, Phân bón, 5 loại Quặng/Đá, Gỗ, Cá, Đồ bãi biển, Công cụ, Khuôn đúc, Món ăn).

### 6.2. Cấu hình Canvas & Thứ tự Lớp (`SortingOrder`) trong Unity 6
Đảm bảo tất cả các Canvas đều dùng chung chuẩn `CanvasScaler`:
- `UI Scale Mode`: **Scale With Screen Size**
- `Reference Resolution`: **`1920 × 1080`**
- `Screen Match Mode`: **Match Width Or Height** • `Match = 0.5`
- Luôn bật `childControlHeight = true`, `childForceExpandHeight = false` trên mọi `VerticalLayoutGroup` để thẻ không bao giờ bị tràn khung.

| Thứ tự (`SortingOrder`) | Canvas hiện có trong Project | Chứa màn hình |
| :---: | :--- | :--- |
| `10` | `Canvas` (Gameplay HUD chính) | Hotbar, HP/Stamina, Đồng hồ, Ví Vàng, Shop, Balo, Rương, Chế tạo, Rèn |
| `120` | `Phase3_WorldUI_Canvas` | Minimap, Bản Đồ Thế Giới (`M`), Trạm Slime, Hội Thoại Cư Dân (`T`) |
| `150` | `Phase2_ProgressionUI_Canvas` | Quest Tracker, Nhật Ký (`J`), Bếp Nấu Ăn |
| `182` | `PetitPlanet_VoyageUI_Canvas` | Banner Đảo Hoang, Du Hành Biển Sao, Chiêu Mộ Cư Dân Đảo Hoang |
| `200` | `Phase1_SystemUI_Canvas` | Pause & Settings (`ESC`), Tổng Kết Ngày, Toast thông báo toàn cục |

> [!IMPORTANT]
> Khi thay thế giao diện mới trong Unity, bạn chỉ cần gán Sprite 9-Slice và Font mới trực tiếp lên các `Image` / `TMP_Text` nằm trong 5 Canvas trên (hoặc cập nhật hàm `CreatePanel` / `CreateButton` trong các Editor Tool `Assets/Editor/Phase*SetupTool.cs` và `ProceduralIslandSetupTool.cs`) là toàn bộ logic code C# giữ nguyên hoạt động 100% không cần viết lại!
