# DATA MODEL — 001-desktop-pet

- **Feature ID:** 001-desktop-pet
- **Phiên bản:** 1.0
- **Ngày tạo:** 29/12/2026
- **Liên kết Spec:** `spec.md` (v1.0)

---

## 1. Tổng quan mô hình dữ liệu

Ứng dụng hoạt động 100% offline và lưu trữ trạng thái dưới dạng tệp JSON cục bộ tại:
`%LOCALAPPDATA%\DesktopPet\state.json` (có thể inject đường dẫn tùy chỉnh khi kiểm thử).

Dữ liệu được chia thành 3 nhóm chính trong đối tượng gốc `AppState`:
1. `Pets`: Danh sách các pet đang hiển thị trên desktop (bao gồm cả pet còn sống lẫn pet đã chết chưa được đưa vào Sổ kỷ niệm).
2. `Memorials`: Danh sách bản ghi kỷ niệm của các pet đã mất và đã được người dùng lưu vào Sổ kỷ niệm.
3. `Settings`: Cấu hình hành vi ứng dụng trên Windows.

---

## 2. Enums (Kiểu liệt kê)

### `PetSpecies`
- `Cat` (`"cat"`) — Mèo
- `Dog` (`"dog"`) — Cún
- `Slime` (`"slime"`) — Slime

### `GrowthStage`
- `Egg` (`0`) — Trứng (`0 ≤ exp < 30`)
- `Baby` (`1`) — Bé (`30 ≤ exp < 150`)
- `Teen` (`2`) — Thiếu niên (`150 ≤ exp < 400`)
- `Adult` (`3`) — Trưởng thành (`exp ≥ 400`)

### `FoodType`
- `Kibble` — Hạt cơ bản (`+20 Satiety`, `+5 Happiness`, `+8 EXP`)
- `RiceBall` — Cơm nắm (`+35 Satiety`, `+5 Happiness`, `+10 EXP`)
- `FishTreat` — Món đặc biệt (`+25 Satiety`, `+20 Happiness`, `+15 EXP`)
- `SweetCake` — Bánh ngọt (`+15 Satiety`, `+30 Happiness`, `+12 EXP`)

### `PetAnimationState` (Runtime — không bắt buộc persist)
- `Idle`
- `Walk`
- `Eat`
- `Happy`
- `Dragged`
- `Sick`
- `Sleep`
- `Dead`

### `WindowLayerMode`
- `AlwaysOnTop` — Luôn nổi trên mọi cửa sổ (mặc định)
- `DesktopBottom` — Nằm dưới các cửa sổ ứng dụng khác

---

## 3. Entities & Value Objects

### 3.1. `PetEntity`

| Trường | Kiểu | Bắt buộc | Ràng buộc / Mặc định | Mô tả |
| --- | --- | --- | --- | --- |
| `Id` | `Guid` | Có | Duy nhất | Định danh pet |
| `Name` | `string` | Có | Đã `Trim()`, độ dài `1..24` ký tự | Tên pet (`FR-002`, `EX-008`) |
| `Species` | `PetSpecies` | Có | `{Cat, Dog, Slime}` | Loài pet |
| `Stage` | `GrowthStage` | Có | Mặc định `Egg`, tiến hóa 1 chiều | Giai đoạn phát triển (`BR-007`) |
| `Satiety` | `double` | Có | Kẹp trong `[0.0, 100.0]`, khi nở = `80.0` | Độ no (`BR-001`, `BR-003`) |
| `Happiness` | `double` | Có | Kẹp trong `[0.0, 100.0]`, khi nở = `80.0` | Độ vui vẻ (`BR-001`, `BR-003`) |
| `Health` | `double` | Có | Kẹp trong `[0.0, 100.0]`, khi nở = `100.0` | Sức khỏe (`BR-001`, `BR-005`) |
| `Exp` | `int` | Có | `≥ 0`, mặc định `0` | Điểm kinh nghiệm (`BR-007`) |
| `IsSick` | `bool` | Có | Mặc định `false` | Trạng thái ốm (`BR-004`) |
| `IsAlive` | `bool` | Có | Mặc định `true` | Trạng thái sống/chết (`BR-005`) |
| `ZeroSatietyMinutes` | `double` | Có | `≥ 0`, mặc định `0` | Thời lượng tích lũy liên tục khi `Satiety == 0` để kích hoạt ốm sau `360` phút (`6 giờ`, `BR-004`) |
| `PositionX` | `double` | Có | Clamp trong `WorkArea` | Tọa độ X trên desktop (`BR-010`) |
| `PositionY` | `double` | Có | Clamp trong `WorkArea` | Tọa độ Y trên desktop (`BR-010`) |
| `CreatedAtUtc` | `DateTimeOffset` | Có | UTC | Thời điểm nhận nuôi |
| `LastUpdatedAtUtc` | `DateTimeOffset` | Có | UTC | Thời điểm cập nhật/mô phỏng gần nhất (`BR-009`) |
| `DiedAtUtc` | `DateTimeOffset?` | Không | `null` nếu còn sống | Thời điểm pet chết (`FR-012`, `BR-009`) |
| `LastFedAtUtc` | `DateTimeOffset?` | Không | Cooldown `3 giây` | Mốc cho ăn gần nhất (`BR-006`) |
| `LastPettedAtUtc` | `DateTimeOffset?` | Không | Cooldown `2s` (Egg) / `5s` (nở) | Mốc vuốt ve gần nhất (`BR-008`) |
| `LastBallRewardAtUtc` | `DateTimeOffset?` | Không | Cooldown `15 giây` | Mốc nhận thưởng bắt bóng gần nhất (`BR-008`) |

### 3.2. `MemorialRecord`

| Trường | Kiểu | Bắt buộc | Mô tả |
| --- | --- | --- | --- |
| `Id` | `Guid` | Có | Mã bản ghi kỷ niệm (trùng `PetEntity.Id`) |
| `Name` | `string` | Có | Tên pet |
| `Species` | `PetSpecies` | Có | Loài pet |
| `HighestStage` | `GrowthStage` | Có | Giai đoạn phát triển cao nhất đạt được |
| `TotalExp` | `int` | Có | Tổng EXP tích lũy |
| `AdoptedAtUtc` | `DateTimeOffset` | Có | Ngày nhận nuôi |
| `DiedAtUtc` | `DateTimeOffset` | Có | Ngày mất |
| `ArchivedAtUtc` | `DateTimeOffset` | Có | Thời điểm đưa vào Sổ kỷ niệm |

### 3.3. `AppSettings`

| Trường | Kiểu | Mặc định | Mô tả |
| --- | --- | --- | --- |
| `WindowLayerMode` | `WindowLayerMode` | `AlwaysOnTop` | Chế độ nổi trên cùng hay nền dưới (`FR-001`) |
| `StartWithWindows` | `bool` | `false` | Khởi động cùng Windows (`FR-014`) |
| `PetsVisible` | `bool` | `true` | Trạng thái đang hiện hay tạm ẩn pet (`FR-014`) |

### 3.4. `AppState` (Root JSON Document)

| Trường | Kiểu | Mặc định | Mô tả |
| --- | --- | --- | --- |
| `SchemaVersion` | `int` | `1` | Phiên bản schema phục vụ migration an toàn |
| `LastSavedAtUtc` | `DateTimeOffset` | UTC | Mốc lưu tệp gần nhất |
| `Pets` | `List<PetEntity>` | `[]` | Danh sách pet trên desktop |
| `Memorials` | `List<MemorialRecord>` | `[]` | Danh sách Sổ kỷ niệm |
| `Settings` | `AppSettings` | mặc định | Cấu hình ứng dụng |

---

## 4. Runtime-Only Models (Không lưu xuống đĩa)

### `PetRuntimeState`
- `PetId`: `Guid`
- `VelocityX`, `VelocityY`: `double` (vận tốc di chuyển / trọng lực)
- `FacingRight`: `bool`
- `IsDragging`: `bool`
- `AnimationState`: `PetAnimationState`
- `AnimationFrameIndex`: `int`
- `AnimationElapsedSeconds`: `double`
- `AiNextActionInSeconds`: `double`
- `SpeechText`: `string?`
- `SpeechRemainingSeconds`: `double`
- `EmotionIcon`: `string?` (`"heart"`, `"hungry"`, `"sick"`, `"sparkle"`, `"none"`)
- `EmotionRemainingSeconds`: `double`

### `BallRuntimeState` (Mini-game Ném bóng)
- `IsActive`: `bool`
- `X`, `Y`: `double`
- `VelocityX`, `VelocityY`: `double`
- `Radius`: `double` (`12px`)
- `BouncesRemaining` / `RemainingSeconds`: `double`

### `PairInteractionTracker`
- `Dictionary<(Guid LowId, Guid HighId), DateTimeOffset>`: lưu mốc tương tác gần nhất của từng cặp pet (cooldown `30 giây`, `BR-008`).

---

## 5. Ví dụ JSON lưu trữ (`state.json`)

```json
{
  "schemaVersion": 1,
  "lastSavedAtUtc": "2026-12-29T07:45:00Z",
  "pets": [
    {
      "id": "8e19b30c-95f6-4c76-a4ea-7df0f8fd2c11",
      "name": "Mochi",
      "species": "Cat",
      "stage": "Baby",
      "satiety": 76.5,
      "happiness": 82.0,
      "health": 100.0,
      "exp": 55,
      "isSick": false,
      "isAlive": true,
      "zeroSatietyMinutes": 0.0,
      "positionX": 640.0,
      "positionY": 920.0,
      "createdAtUtc": "2026-12-29T06:00:00Z",
      "lastUpdatedAtUtc": "2026-12-29T07:45:00Z",
      "diedAtUtc": null,
      "lastFedAtUtc": "2026-12-29T07:10:00Z",
      "lastPettedAtUtc": "2026-12-29T07:20:00Z",
      "lastBallRewardAtUtc": null
    }
  ],
  "memorials": [],
  "settings": {
    "windowLayerMode": "AlwaysOnTop",
    "startWithWindows": false,
    "petsVisible": true
  }
}
```

---

## 6. Invariants & Quy tắc toàn vẹn dữ liệu

1. `SchemaVersion` luôn là số nguyên dương; nếu file JSON hỏng hoặc thiếu trường quan trọng, `JsonStateRepository` sao lưu file lỗi sang `state.corrupt.<yyyyMMddHHmmss>.json` và trả về `AppState` mặc định hợp lệ (`EX-001`).
2. `Satiety`, `Happiness`, `Health` luôn được chuẩn hóa `Math.Clamp(value, 0.0, 100.0)` ở cả khi tính toán lẫn khi nạp từ JSON.
3. Khi `Stage == Egg`, `ZeroSatietyMinutes == 0`, `IsSick == false`, `IsAlive == true`.
4. Khi `IsAlive == false`, `Health == 0` và `DiedAtUtc != null`.
5. Ghi file sử dụng mẫu atomic write: ghi ra `state.json.tmp`, flush xuống đĩa, rồi `File.Move(tmp, target, overwrite: true)` để chống hỏng file khi mất điện/tắt đột ngột (`NFR-005`).
