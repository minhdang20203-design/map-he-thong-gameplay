# TÀI LIỆU NỀN MÓNG DỰ ÁN — RENDERMAP (MASTER PROJECT FOUNDATION BIBLE v1.0)

> **Trạng thái:** ĐÃ CHỐT CỨNG (LOCKED FOUNDATION)  
> **Engine:** Unity `6000.6.9f1` (Unity 6.6) — URP 2D  
> **Thể loại:** 2D Top-Down Pixel Art Action-Farming RPG — **Co-op tối đa 8 người** (Tách cảnh độc lập kiểu *Stardew Valley* + Đánh Boss hành động tốc độ cao)  
> **Chuẩn Đồ Họa Khóa Cứng:** **`32 × 32 px / ô` (`PPU = 32`)** — Hệ màu kép **Option B (Nông trại tươi sáng)** + **Option C (Map Đánh Boss huyền bí)**

---

## PHẦN I — THIẾT KẾ GAME (CORE GDD)

> *Ghi chú phạm vi v1.0:* **Cốt truyện (Narrative)** và **Bảng chỉ số cân bằng / Cây tiến trình chi tiết (Stats & Progression Math)** được chủ đích để trống cho giai đoạn tiếp theo sau khi xong Vertical Slice chơi được.

### 1. Tầm Nhìn & Trải Nghiệm Cốt Lõi
- **Hai nhịp cảm xúc bổ trợ lẫn nhau:**
  1. **Nhịp Thư Giãn — Nông Trại & Làng (`Palette A — Option B`):** Tươi sáng, trong trẻo, tối đa 8 bạn bè cùng khai hoang, cuốc đất, tưới nước, thu hoạch, nuôi thú, xây dựng nông trại và ngắm chu kỳ **Sáng → Chiều → Tối**.
  2. **Nhịp Kịch Tính — Map Đánh Boss Riêng (`Palette B — Option C`):** Bước qua Cổng Boss là chuyển sang không gian đá bazan tím khói + hồ chàm đầy uy lực; combat hành động tốc độ cao, né đòn i-frame phản hồi tức thì, đọc chiêu Telegraph sáng rực và phối hợp 1–8 người hạ Boss!

### 2. Vòng Lặp Gameplay Chính (Core Gameplay Loop — Co-op 8 Người)

```text
[1. SÁNG 06:00 — NÔNG TRẠI (OPTION B)]
   Tưới cây -> Thu hoạch -> Chăm thú -> Chế biến thức ăn / Bình hồi máu / Nâng cấp vũ khí
                                     │
         ┌───────────────────────────┴───────────────────────────┐
         ▼ (Nhóm đi Farm / Xây dựng)                             ▼ (Nhóm 1–8 người bước vào Cổng Boss)
[2A. PHÁT TRIỂN NÔNG TRẠI]                              [2B. MAP ĐÁNH BOSS ĐỘC LẬP (OPTION C)]
   Mở rộng ruộng, xây Chuồng/Nhà,                          Chiến đấu tốc độ cao, né đòn tức thì,
   bán nông sản (Shipping Bin) lấy Vàng                    hồi sinh đồng đội -> Hạ Boss lấy
                                                           Nguyên liệu hiếm + Hạt giống huyền thoại
         └───────────────────────────┬───────────────────────────┘
                                     ▼
[3. TỐI 20:00–02:00 — VỀ LÀNG NGỦ QUA NGÀY]
   Cả phòng lên giường (hoặc tự ngất 02:00) -> Kết toán ngày (Mọc cây, Trả tiền bán hàng, Hồi Boss)
   -> AUTO-SAVE JSON TRÊN MÁY HOST -> Bắt đầu ngày mới!
```

### 3. Luật Thời Gian, Kinh Tế & Co-op 8 Người
- **Chu kỳ 1 ngày:** **15 phút thực** (`06:00 → 17:00` Sáng/Trưa, `17:00 → 20:00` Hoàng hôn, `20:00 → 02:00` Đêm). Đồng hồ chạy liên tục theo máy Host — **KHÔNG dừng thời gian khi 1 người mở túi đồ**.
- **Độc lập khu vực (Multi-Location kiểu *Stardew Valley*):** Cùng lúc có thể có 4 người trồng rau ở Nông trại, 1 người vào Nhà nấu ăn, và 3 người đang đánh Boss ở `BossArena_01`.
- **Ví tiền:** Có công tắc tùy chọn khi Host tạo phòng: **Quỹ Chung (Shared Pool)** hoặc **Ví Riêng (Individual Wallets)**.
- **Cơ chế Nông trại:**
  - Chuỗi chuẩn 4 bước trên lưới `32×32`: **Đất cỏ → Cuốc (Dry Soil) → Gieo hạt → Tưới nước (Wet Soil)** → qua ngày tự tăng 1 giai đoạn sinh trưởng (4 giai đoạn: Hạt → Mầm → Lớn → Thu hoạch).
  - Mọi thao tác trên ô đất (cuốc, gieo, tưới, thu hoạch, đóng/mở rương) do **Host xác thực (Single Authority)** để chống trùng lặp / đúp vật phẩm khi 2 người bấm cùng 1 ô đất cùng lúc!
- **Cơ chế Chiến đấu & Đánh Boss:**
  - **Tách Vũ khí & VFX:** Nhân vật di chuyển mượt (4/8 hướng), còn vũ khí + vệt chém (Slash VFX) + phép thuật xoay tự do theo hướng chuột/hướng ngắm.
  - **Né đòn (Dash / Roll i-frame):** Có khung bất tử ngắn, **phản hồi tức thì bằng Client Prediction** kể cả khi mạng lag.
  - **Scale theo số người trong phòng Boss:** Khi trận Boss bắt đầu (hoặc có người mới bước vào cửa Boss), HP Boss tự điều chỉnh theo số người chơi hiện có trong `ZoneId` của Boss Arena.
  - **Đồng đội gục ngã & Loot riêng:** Trong trận Boss, người hết máu chuyển sang trạng thái *Gục ngã (Downed)* cho phép đồng đội đứng cạnh cứu trong 3 giây (chỉ thua khi toàn bộ người trong phòng Boss cùng gục). Phần thưởng Boss rơi theo kiểu **Instanced Loot (mỗi người thấy & nhặt phần thưởng riêng)** tránh tranh đồ.

---

## PHẦN II — KIẾN TRÚC KỸ THUẬT, MẠNG CO-OP 8 NGƯỜI, THƯ MỤC, STATE & SAVE/LOAD

### 1. Quyết Định Kiến Trúc Mạng (Networking ADR — Unity `6000.6.9f1`)

*(Hiện trạng `Packages/manifest.json`: chưa cài gói multiplayer nào — ghi nhận chính thức trước khi cài.)*

| Hạng mục | Quyết định đã chốt | Lý do quyết định |
|---|---|---|
| **Mô hình & Kết nối** | **Client-Hosted Listen Server** + **Join by Code** (qua Unity Multiplayer Services: `CreateSessionAsync` / `JoinSessionByCodeAsync` + **Relay**) | Chơi Co-op bạn bè tin cậy tối đa 8 người, **0 đồng tiền thuê server**, bạn bè ở mạng nhà nối qua Relay không cần mở port. Host rời phòng sẽ kết thúc phiên sau khi lưu Save. |
| **Netcode Stack** | **Unity Netcode (`com.unity.netcode`)** — lớp **`GhostObject` / `GhostBehaviour`** | Yêu cầu cốt tử: **di chuyển & né đòn Boss phản hồi tức thì kể cả khi ping cao** → bắt buộc cần Prediction & Rollback (NGO không có vòng lặp rollback-and-replay). Dùng `GhostObject` để giữ nguyên workflow GameObject 2D (Tilemap, URP 2D Lights, SpriteRenderer, Y-Sort). |
| **Host Mode** | **Single-World Host Mode** (`Netcode.StartAsHost`) | `GhostObject` chỉ hỗ trợ Single-World Host và tiêu tốn CPU/RAM thấp nhất trên máy Host. Session chỉ quản lý thành viên & cấp Relay allocation; gán Relay `INetworkStreamDriverConstructor` vào `NetworkStreamReceiveSystem.DriverConstructor` trước khi gọi `Netcode.StartAsHost` / `Netcode.Connect` (không dùng default network handler của Session). |
| **Multi-Location Độc Lập** | **1 Persistent Runtime Scene + Spatial Zone Offsets (`ZoneId`)** | Giải pháp chuẩn cho 2D tách cảnh kiểu *Stardew* trên Single-World Host: Farm `(0, 0)`, Đảo Cây Thế Giới `(0, 600)`, Nội thất `(0, -2000)`, Boss Arena #1 `(2000, 0)`, Boss Arena #2 `(4000, 0)`... Host mô phỏng mọi vùng đang có người mà **không xung đột vật lý**, còn mỗi Client chỉ bật Tilemap/Camera/Zoom/BGM/Đèn URP 2D theo `ZoneId` cục bộ của mình! |

#### 4 Ngân Sách Mạng Khóa Cứng (Network Budgets)
1. **Số người chơi:** Tối đa **8** (1 Host + 7 Client).
2. **Số Ghost liên quan mỗi Client:** **~60 – 120 ghosts** trong cùng `ZoneId` (8 người chơi + 1 Boss + ~30 đạn/quái hoạt động + ~40 thú/vật phẩm rơi). **CẤM** biến từng cây trồng/ô đất thành `GhostObject` riêng — toàn bộ lưới nông trại dùng **Chunk/Grid Delta State**!
3. **Tần số mô phỏng & gửi gói:** **60 Hz** simulation tick / **20–30 Hz** snapshot send rate.
4. **Băng thông mục tiêu:** **≤ 40–60 KB/s** mỗi Client (tổng upload Host cho 7 Client **≤ 400 KB/s** — chạy mượt trên mạng gia đình).

#### 6 Luật Bắt Buộc Chống Lỗi Single-World Host & `GhostObject`
1. **Không viết `if (IsServer) ... else ...`:** Trên Single-World Host cả `IsServer` lẫn `IsClient` đều `true` → luôn tách 2 khối `if (IsServer)` và `if (IsClient)` độc lập.
2. **Chống nhân đôi VFX/object trên Host:** Mọi `ServerToClient` RPC làm nhiệm vụ hiển thị phải kiểm tra `if (!IsServer)` (hoặc idempotent) để Host không chạy 2 lần.
3. **Tắt Automatic Bootstrap (`AutoConnectPort = 0`):** Client vào phòng tuyệt đối không được tạo sẵn Host/Server World trong tiến trình (tránh lỗi chiếm cổng 7979 hoặc rơi về IPC loopback).
4. **Bật `Application.runInBackground = true`** toàn dự án để máy Host không bị đóng băng làm rớt mạng 7 người chơi khi Alt-Tab.
5. **Quy ước file & namespace:** Mỗi `GhostBehaviour` nằm ở **1 file `.cs` riêng trùng tên class**; **không đặt segment namespace tên `Netcode`** (tránh che `Netcode` facade); chỉ tạo `GhostObject` từ Prefab đăng ký (không đặt trực tiếp trên Scene).
6. **Vật lý 2D & Dự đoán (Prediction):** Vì `GhostObject` chạy prediction replay, chuyển động nhân vật & né đòn dùng **Kinematic 2D Grid/Collider Sweep tự kiểm soát** (nhẹ, chuẩn xác, dễ đồng bộ 60Hz hơn `Rigidbody2D` rollback); mọi mảnh vỡ/lá bay/hạt mưa chạy cục bộ 100% không replicate. Luôn xác nhận API `Runtime/GameObjectLayer/` trong phiên bản `com.unity.netcode` cài thực tế và kiểm thử bằng **Multiplayer Play Mode (Host + Clone có bật độ trễ giả lập)**.

---

### 2. Cấu Trúc Thư Mục Chuẩn Production (Tách Rạch Ròi Nguồn Art & Unity `Assets`)

```text
RenderMap/
├── ArtSource/                                # NGOÀI Assets/ — Unity không import (giữ dự án nhẹ!)
│   ├── Palettes/                             # .gpl gốc (Palette A 46 màu & Palette B 39 màu)
│   ├── Aseprite/                             # File làm việc .aseprite nhiều layer
│   ├── Raw_AI_PixelLab/                      # Ảnh thô từ ChatGPT / Gemini / PixelLab
│   └── Docs_Handoff/                         # Bản sao tài liệu thiết kế & bảng tỉ lệ
├── Documentation/
│   ├── PROJECT_FOUNDATION_BIBLE.md           # Tài liệu nền móng chuẩn này
│   └── Redesign_CleanSlate/                  # Hồ sơ Handoff Art v4 (32x32)
└── Assets/
    └── _Project/                             # TOÀN BỘ TÀI SẢN CHÍNH THỨC CỦA GAME
        ├── Art/
        │   ├── Tilesets/
        │   │   ├── Overworld_OptB/           # PNG sạch 32x32 (StoneBase, CliffWall, Grass, Water, Farm...)
        │   │   └── BossArena_OptC/           # PNG Palette Swap 1-1 cho Map Boss
        │   ├── Characters/                   # Sprite nhân vật 32x64 (PPU 32)
        │   ├── Props_Buildings/              # Cây, Nhà 6x6, Chuồng 8x7, Cổng Boss 5x6, Đèn đá
        │   ├── Bosses_Enemies/               # Boss 192–256px, Quái, Telegraph VFX
        │   ├── Items_UI/                     # Icon 32x32 (art 24x24), Khung HUD, Font Pixel Việt
        │   ├── RuleTiles/                    # RuleTile assets + Tile Palettes
        │   └── Atlases/                      # SpriteAtlas (2048x2048) gom draw call
        ├── Audio/
        │   ├── Mixer/                        # MainAudioMixer (Master -> BGM / SFX / Ambience / UI)
        │   ├── BGM/
        │   ├── SFX/
        │   └── Ambience/
        ├── Data/                             # ScriptableObject Catalogs (Data-Driven ID Registry!)
        │   ├── Crops/                        # SO_Crop_Turnip.asset ("crop_turnip"), ...
        │   ├── Items/                        # SO_Item_Wood.asset, SO_Tool_Hoe.asset, ...
        │   ├── Buildings/
        │   ├── Bosses/
        │   ├── Lighting/                     # SO_LightingPreset_Morning / Sunset / Night / Boss
        │   └── Zones/                        # SO_Zone_Farm (0,0), SO_Zone_Boss01 (2000,0)
        ├── Prefabs/
        │   ├── Networking/                   # Registered GhostObject Prefabs (Player, Boss, Drops)
        │   ├── WorldZones/                   # Prefab/Sub-chunks từng khu vực
        │   ├── Props/
        │   ├── VFX/
        │   └── UI/
        ├── Scenes/
        │   ├── 00_MainMenu_Lobby.unity       # Tạo phòng / Nhập mã phòng / Chọn ví tiền & nhân vật
        │   ├── 01_PersistentGame.unity       # Bootstrap mạng + World Zones + Hệ thống cốt lõi
        │   └── 99_VerticalSlice_Test.unity   # Scene 40x30 test ánh sáng Sáng/Chiều/Tối & Boss
        ├── Shaders/                          # URP 2D Water Reflection, Hit Flash, Palette Swap LUT
        ├── Settings/                         # URP 2D Renderer, Volume Profiles, InputActions
        └── Scripts/                          # Chia Assembly Definitions (.asmdef) tránh rối dependency!
            ├── Core/                         # Game.Core.asmdef (Events, SaveSystem, GridMath, ZoneId)
            ├── Data/                         # Game.Data.asmdef (ScriptableObject Definitions & Catalog)
            ├── Networking/                   # Game.Networking.asmdef (Session/Relay, Ghost wrappers — KHÔNG đặt tên "Netcode"!)
            ├── Gameplay/                     # Game.Gameplay.asmdef (Player, FarmGrid, Combat, BossAI, DayNight)
            ├── Presentation/                 # Game.Presentation.asmdef (URP2D Lighting, CameraZone, YSort, Audio)
            ├── UI/                           # Game.UI.asmdef (HUD, Inventory, Lobby, BossReady)
            └── Editor/                       # Game.Editor.asmdef (Tools nhập/cắt 32x32, Auto-PaletteSwap)
```

*(Ghi chú Git: dùng `.gitignore` chuẩn Unity — bỏ qua `Library/`, `Temp/`, `Obj/`, `Build/`, `Logs/`, `UserSettings/`, và cân nhắc Git LFS cho file PNG/audio lớn.)*

---

### 3. Kiến Trúc Quản Lý State (3 Lớp Rạch Ròi) & Hệ Thống Save / Load

#### 3 Lớp Quản Lý Trạng Thái (State Management)
1. **Lớp 1 — Static Catalog (`ScriptableObject` Registry, chỉ đọc):**
   - Mọi vật phẩm, cây trồng, công trình, công thức, Boss đều tra cứu qua **`string Id`** cố định (VD: `"crop_turnip"`, `"boss_forest_01"`). Không bao giờ lưu reference Object của Unity vào file Save hay gói mạng!
2. **Lớp 2 — Authoritative World & Session State (Host nắm nguồn chuẩn duy nhất):**
   - `WorldClockState`: `dayNumber`, `season`, `timeOfDayMinutes`, `weatherId`.
   - `FarmWorldState`: Lưu dạng mảng gọn theo `Chunk (16×16 ô)` — mỗi ô chỉ tốn vài byte (`soilState: None/Dry/Wet`, `cropId`, `growthStage`, `daysWatered`).
   - `SharedEconomyAndChests`: `walletMode (Shared/Individual)`, `sharedGold`, danh sách rương theo `(zoneId, gridPos)`.
   - `PlayerRosterState`: Lưu theo **`PersistentPlayerId` (GUID ổn định theo tài khoản/máy)** để 7 người bạn thoát ra hôm sau vào lại vẫn nhận đúng túi đồ, trang bị và ví tiền riêng.
   - `BossEncounterState`: Trạng thái từng Boss Arena (`Idle / Fighting / DefeatedToday`, danh sách `ZoneId` người tham chiến).
3. **Lớp 3 — Local Presentation State (Chạy 100% cục bộ trên từng máy, KHÔNG replicate):**
   - `LocalZoneViewController`: Dựa vào `ZoneId` của nhân vật cục bộ để bật/tắt Tilemap, đổi `Camera Confiner` + Zoom (`1.0×` Nông trại / `1.25×` Map Boss), chuyển `URP 2D Lighting Preset` (`Option B Sáng/Chiều/Tối` ↔ `Option C Map Boss`), và crossfade BGM.

#### Kiến Trúc Save / Load (An Toàn Cho Co-op 8 Người)
- **Vị trí lưu:** Máy Host giữ toàn bộ file tại `Application.persistentDataPath/Saves/<WorldId>/world.json`.
- **Ghi an toàn (Atomic Write + Backup):** Luôn ghi ra `world.tmp` → kiểm tra hợp lệ → đổi tên bản cũ sang `world.bak` → đổi `world.tmp` thành `world.json` (mất điện giữa chừng không bao giờ hỏng Save!).
- **Thời điểm Save:** Tự động khi **ngủ qua ngày** + nút **Save & Exit** của Host.
- **Khung JSON chuẩn (`schemaVersion: 1`):**
  ```json
  {
    "schemaVersion": 1,
    "worldId": "farm_001",
    "walletMode": "Shared",
    "sharedGold": 1250,
    "clock": { "day": 14, "season": 0, "weather": "Clear" },
    "farmChunks": [
      { "chunkX": 0, "chunkY": 0, "tiles": [ { "x": 4, "y": 7, "soil": 2, "cropId": "crop_turnip", "stage": 2 } ] }
    ],
    "buildings": [ { "id": "bldg_coop", "zoneId": 0, "x": 12, "y": 15 } ],
    "chests": [ { "zoneId": 0, "x": 9, "y": 14, "slots": [ { "itemId": "item_wood", "qty": 45 } ] } ],
    "bossProgress": { "defeatedBossIds": ["boss_forest_01"] },
    "players": {
      "guid-host-001": { "name": "Host", "gold": 500, "inventory": [], "equippedWeaponId": "wpn_iron_sword" },
      "guid-friend-002": { "name": "BanA", "gold": 320, "inventory": [], "equippedWeaponId": "wpn_oak_bow" }
    }
  }
  ```

---

### 4. Camera, UI, Input, Sorting Layers & Physics2D (Khóa Cứng Cho `PPU 32`)

- **Camera (`PixelPerfectCamera` URP 2D):**
  - `Assets Pixels Per Unit = 32`.
  - **Nông trại / Làng:** `Reference Resolution = 640 × 360` (`20 × 11.25` ô — scale nguyên `×3` trên 1080p, `×6` trên 4K, nhìn to rõ ấm cúng).
  - **Map Đánh Boss (8 người):** Mở rộng khung nhìn lên `960 × 540` (`30 × 16.875` ô — scale nguyên `×2` trên 1080p, `×4` trên 4K) để quan sát trọn Boss `256×224 px` và đường đạn!
- **Input (`com.unity.inputsystem` `1.20.1`):** Hỗ trợ song song **Bàn phím + Chuột** (WASD di chuyển, Chuột trái đánh/cuốc, Chuột phải/Space né đòn) và **Tay cầm (Gamepad)**.
- **UI Framework:** Dùng thống nhất **uGUI (`com.unity.ugui` `2.6.0` + TextMeshPro)** cho HUD & Menu pixel (dễ đồng bộ hiệu ứng pixel crisp & hoạt ảnh pop-up) kèm **Font Pixel hỗ trợ đầy đủ tiếng Việt có dấu** (VD: *iCiel / SVN / Noto Pixel VN / Fusion Pixel*).
- **Audio Mixer (4 nhóm chuẩn):** `Master` → `BGM` | `SFX` | `Ambience` (thác nước, gió, côn trùng đêm) | `UI`.
- **Bảng 8 Sorting Layers Chuẩn (cho 3 tầng cao độ `H0..H3`):**
  1. `00_Water` (Hồ Sapphire + Shader phản chiếu)
  2. `01_WaterDetail` (Bọt sóng bờ, cầu tàu gỗ)
  3. `02_Tier1_Ground` (Vách H1 + Đá H1 + Cỏ H1)
  4. `03_Tier2_Ground` (Vách H2 + Cầu thang #1 + Đá H2 + Cỏ H2 + Đất cày Farm)
  5. `04_Tier3_Ground` (Vách H3 + Cầu thang #2 + Đá H3 + Cỏ H3)
  6. `05_Objects_YSort` (`Transparency Sort Axis = (0, 1, 0)` — 8 Người chơi, Thú nuôi, Cây trồng, Cây cối, Công trình, Đèn đá, Quái & Boss)
  7. `06_VFX_Combat` (Vệt chém, phép thuật, sát thương bay, Telegraph)
  8. `07_Lighting_Post` (Bóng tán cây mềm, sương nhẹ, URP 2D Volume)
- **Ma Trận Va Chạm 2D (`Physics2D` Layers):**
  - `Player` **KHÔNG** va chạm `Player` (8 người đi xuyên qua nhau, không bao giờ kẹt cầu thang hay cửa nhà!).
  - `PlayerAttack` chỉ trúng `Enemy / Boss / Breakable` (tắt Friendly Fire).
  - `EnemyAttack` chỉ trúng `Player` (bỏ qua khi đang trong `i-frame` né đòn).
  - `WorldWall` chặn `Player / Enemy / Boss` (chỉ đặt ở chân vách đá & phần chân 40–55% của công trình/gốc cây).

---

## PHẦN III — BỘ QUY CHUẨN PIXEL ART KHÓA CỨNG (`32 × 32 PX — PPU 32`)

### 1. Thông Số Kỹ Thuật Sprite Khóa Cứng
- **Kích thước 1 ô lưới (Tile):** **`32 × 32 px`** (`1 Unity Unit = 32 px`, **`PPU = 32`** xuyên suốt **100% cả Map Nông Trại lẫn Map Đánh Boss** — tuyệt đối không đổi PPU giữa các Scene!).
- **Unity Import Settings:** `Filter Mode = Point (no filter)`, `Mip Maps = Off`, `Compression = None` (`RGBA 32 bit`), `Mesh Type = Full Rect` cho Tile.
- **Alpha & Cạnh:** **Alpha cứng `0` hoặc `255`**, cấm anti-aliasing mờ ở viền ngoài sprite.
- **Pivot bắt buộc:** Tile lưới đặt `Center`; mọi đối tượng đứng trên đất (Nhân vật, Cây trồng, Cây, Đèn, Công trình, Boss) đặt **`Bottom-Center` (giữa đáy chân)** để `Y-Sort` chính xác 100%.

### 2. Bảng Tỉ Lệ Chuẩn Toàn Game (`32 × 32 px / ô` — xem sơ đồ `05_scale_and_proportion_chart.png`)

| Nhóm | Đối tượng | Kích thước (Ô lưới) | Kích thước Pixel (`PPU 32`) | Footprint Collider |
|---|---|---:|---:|---|
| **Nhân vật** | Người chơi & NPC *(Mốc chuẩn)* | `1 × 2 T` | **`32 × 64 px`** | `0.8 × 0.6 T` |
| **Thú nuôi** | Gà, Vịt, Mèo / Cừu, Lợn / Bò, Ngựa | `1×1` / `1.5×1.5` / `2×2 T` | `32×32` / `48×48` / `64×64 px` | `0.7` – `1.6 T` |
| **Vật phẩm** | Icon Túi đồ, Công cụ, Đồ rơi mặt đất | `1 × 1 T` | Canvas **`32 × 32 px`** *(art gọn trong `24×24`)* | Trigger nhặt |
| **Nông sản** | Cây thấp (Củ cải, Dâu) / Cây cao (Lúa, Cà chua) | `1×1.5` / `1×2 T` | `32×48` / `32×64 px` (4 giai đoạn) | Không / `0.7×0.5 T` |
| **Cây cối** | Bụi rậm / Cây ăn quả / Cây Thông / Cây Sồi | `2×1.8` / `3×4` / `3×5` / `4×5 T` | `64×56` / `96×128` / `96×160` / `128×160 px` | Chỉ bọc gốc (`1–1.6 T`) |
| **Địa hình** | Vách đá H2/H3 & Cầu thang 3×3 / Vách sát nước H1 | `3×3 T` / cao `2 T` | **`96 × 96 px`** / cao **`64 px`** | Chân vách / thành thang |
| **Công trình** | Đèn đá, Hàng rào / Giếng, Shipping Bin | `1×2`, `1×1.5` / `2×2 T` | `32×64`, `32×48` / `64×64 px` | `0.7` – `1.8 T` |
| **Nhà & Chuồng** | Chuồng gà / Nhà ở / Chuồng lớn & Quán trọ | `4×4` / `6×6` / `8×7 T` | `128×128` / `192×192` / `256×224 px` | Chân tường 45–55% *(Cửa rộng `48–64 px`)* |
| **Boss & Cổng** | Cổng Boss / Mini-Boss / **Main Boss** | `5×6` / `3.5×3.5` / **`6×6–8×7 T`** | `160×192` / `112×112` / **`192×192–256×224 px`** | Vòm mở `96 px` / chân Boss `4×2.4 T` |
| **Landmark** | **Cây Thế Giới (World Tree)** | `14 × 16 T` | **`448 × 512 px`** | Gốc rễ `5.5 × 3.2 T` (có hốc cửa) |

### 3. Quy Tắc Đổ Bóng, Ánh Sáng & Viền (Shading & Outline Bible)
1. **Neutral-Bright Albedo (Luật Sống Còn Cho Sáng/Chiều/Tối):** Texture gốc **KHÔNG** tô sẵn nắng vàng cam 4 giờ chiều hay quầng sáng đèn. Đá vôi giữ độ bão hòa thấp (`S ≈ 8%–18%`), cỏ xanh xuân cân bằng (`Hue ~104°–118°`), đèn đá vẽ trạng thái tắt + tách `Emission Mask` cho `Point Light 2D`.
2. **Hướng sáng cố định:** Nguồn sáng chính từ **Trên–Trái (Top-Left)** — mặt trên và mép trái bắt sáng (`Rim Edge`), mặt dưới và mép phải tối dần.
3. **Quy tắc Viền (Selective Colored Outlines — CẤM VIỀN ĐEN `#000000`):**
   - Mọi vật thể dùng **màu tối nhất cùng dải chất liệu (Sel-Out)**: Đá dùng `#191C26` (Farm) / `#15121F` (Boss); Cỏ dùng `#192F22`; Gỗ dùng `#231E1D`; Tán cây dùng `#11221B`.
   - Mặt nền đi lại (`StoneBase`, `GrassOverlay`, `Water`) **KHÔNG** kẻ viền ngoài đậm để mắt người chơi luôn tập trung vào nhân vật, nông sản và chiêu thức Boss!
4. **Quy tắc Đổ bóng (3 lớp):**
   - *Khe bóng tiếp xúc (AO)* nằm ngay trong pixel art ở chân vách đá, chân cỏ 1px (`#192F22`), khe cổ bậc cầu thang.
   - *Bóng chân nhân vật / Cây / Nhà:* Dùng Sprite elip bán trong suốt (`alpha ~35–45%`, màu chàm tối `#191C26`) đặt dưới chân, giúp nhân vật bám chắc mặt đất.
   - *Bóng phản chiếu mặt hồ & ánh sáng động Sáng/Chiều/Tối:* Giao hoàn toàn cho **URP 2D Water Reflection Shader + Global Light 2D + URP Volume + Point Light 2D**.

### 4. Hai Bảng Màu Master Khóa Cứng (`.gpl` Khớp Chỉ Số 1-1 Cho Aseprite)
- **Palette A — Overworld / Nông trại (`46 màu`):** [palette_overworld_farm_aseprite.gpl](file:///Users/minhdak/RenderMap/Documentation/Redesign_CleanSlate/palette_overworld_farm_aseprite.gpl)
  - Đá vôi (8): `#191C26` `#2E313D` `#4A484B` `#69625C` `#867E74` `#A39B8F` `#C2BAB0` `#DFD8CE`
  - Cỏ xanh xuân (7): `#192F22` `#284B2E` `#3D6A3B` `#568746` `#70A254` `#90BD66` `#B6D782`
  - Hồ Sapphire (6): `#132E4D` `#19436C` `#205985` `#3378A6` `#6EB2D4` `#E0F2FA`
  - Gỗ sồi (5): `#231E1D` `#3F3530` `#5E5146` `#807365` `#A39686`
  - Tán rừng (5): `#11221B` `#1C392A` `#2B5338` `#447448` `#6B9B5E`
  - Đất cày & Nông sản (7): `#261A16` `#473127` `#6A4B3A` `#8C684F` `#D94B43` `#F0B93C` `#F5F2E4`
  - Cây Thế Giới & Đèn (8): `#3D1114` `#6E1D1B` `#A63522` `#D45F2A` `#F0A33A` `#FFEBA0` `#7A8A76` `#F4F1DF`
- **Palette B — Map Đánh Boss Riêng (`39 màu`, Swap 1-1 từ Nhóm 1–5):** [palette_boss_arena_aseprite.gpl](file:///Users/minhdak/RenderMap/Documentation/Redesign_CleanSlate/palette_boss_arena_aseprite.gpl)
  - Đá bazan tím (8): `#15121F` `#272033` `#3B3147` `#50445D` `#655873` `#7D718C` `#9B91AA` `#BFB7CC`
  - Rêu ngọc bích (7): `#132325` `#1E3738` `#2B4F4B` `#3B685E` `#508272` `#6E9E8A` `#95BFA9`
  - Hồ chàm (6): `#161634` `#212149` `#2E2E60` `#41447C` `#6D78AD` `#C8D8F2`
  - Gỗ cổ tối (5): `#1B1422` `#312438` `#493650` `#644D6B` `#846D8A`
  - Tán đêm (5): `#0E1A1E` `#172C31` `#234144` `#355C5A` `#537E77`
  - Đèn & VFX Boss (8): `#FFEBA0` `#F2A23C` `#B85A26` `#FF3B5C` `#FF8A3D` `#5CE6FF` `#C46BFF` `#FFFFFF`

#### Bảng Preset Ánh Sáng URP 2D
| Thời điểm / Khu vực | `Global Light 2D` | Intensity | Shadow Tint (`Volume`) | `Point Light 2D` |
|---|---|---:|---|---|
| **Farm — Sáng (08:30)** | `#FFFDF5` | `1.06` | `#D8ECFF` | `0.0` (Tắt) |
| **Farm — Trưa (12:00)** | `#FFFFFF` | `1.02` | `#E6F0FA` | `0.0` (Tắt) |
| **Farm — Chiều (17:30)** | `#FFAE78` | `0.94` | `#4A2B5E` | `#FFB655` (`0.65`) |
| **Farm — Tối (22:30)** | `#4A6CB8` | `0.46` | `#1B294B` | `#FFA844` (`1.45`) |
| **Boss Arena (`Option C`)** | `#9AA6D6` | `0.78` | `#1C1530` | Lò lửa `#FF9E42` (`1.20`) + VFX Bloom |
