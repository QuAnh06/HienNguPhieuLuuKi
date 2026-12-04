# Kiến trúc Hệ thống — Game 2D Action RPG (`Game2DCombat`)

> Tài liệu phân tích kiến trúc mã nguồn `Assets/Scripts/` phục vụ ôn tập và thuyết trình bảo vệ đồ án.

---

## 1. Tổng quan Dự án & Công nghệ Nền tảng

- **Engine & Pipeline**: Unity 6 (`6000.6.9f1`), **URP 2D** (Universal Render Pipeline 2D).
- **Hệ thống Input**: **New Input System** (`activeInputHandler: 1`, tạo qua `Player Controls.inputactions` -> auto-generated `Player Controls.cs`). Không sử dụng legacy `Input.*`.
- **Camera & Depth 2.5D**:
  - `CinemachineCamera` theo dõi `Player` kết hợp `CinemachineConfiner2D` giới hạn khung hình trong vùng `CameraBounds` khớp với `ForestGround`.
  - Chế độ sắp xếp chiều sâu theo trục Y (`TransparencySortMode.CustomAxis (0, 1, 0)`).
- **Luồng Scene chính (Build Settings)**:
  - Index `0`: `Assets/Scenes/MainMenu.unity` (Màn hình mở đầu & bảng hướng dẫn).
  - Index `1`: `Assets/Scenes/SampleScene.unity` (Màn chơi chính: Forest Map, Combat, 3 loại Enemy, HUD, Pause, Victory/GameOver).

### Cấu trúc Thư mục Dự án

```text
Game2DCombat/
├── Assets/
│   ├── Scripts/                  # Toàn bộ mã nguồn Runtime (Assembly-CSharp)
│   │   ├── Player/               # Điều khiển Player, Máu, Quản lý vũ khí đang cầm, Input (generated)
│   │   ├── Combat/               # Interfaces (IWeapon, IDamageable), ScriptableObject WeaponInfo, Kiếm/Cung/Gậy/Laser/Đạn
│   │   ├── Enemy/                # FSM EnemyAI, Pathfinding, EnemyHealth & 3 lớp quái (Slime, Shooter, Grape)
│   │   ├── UI/                   # MainMenu, Hotbar, PlayerHUD, PauseMenu, Victory/GameOver, Cursor
│   │   ├── Misc/                 # EconomyManager, Knockback, Flash, SpriteFade, HeartVisual, Indestructible
│   │   └── *.cs (Root)           # Pickup, PickupSpawner, Destructible, DamageSource
│   ├── Editor/                   # Editor-only Tooling (Assembly-CSharp-Editor) — tự động hóa dựng Prefab/UI lúc phát triển, KHÔNG biên dịch vào bản build runtime
│   ├── Prefabs/                  # Prefab Player, Weapons, Enemies (BlueSlime, Ghost, Grape), Pickups, UI Canvas
│   ├── ScriptableObjects/        # Dữ liệu cấu hình WeaponInfo (Sword, Bow, Staff)
│   ├── Animations/               # Animator Controllers & Animation Clips
│   └── Scenes/                   # MainMenu.unity, SampleScene.unity
└── docs/                         # Bộ tài liệu kiến trúc & luồng hoạt động (ngoài Assets/, Unity không import)
```

---

## 2. Kiến trúc Phân tầng (Layered Architecture)

Hệ thống trong `Assets/Scripts/` được tổ chức theo 4 tầng rõ ràng nhằm giảm phụ thuộc chéo (Low Coupling) và tăng khả năng tái sử dụng (High Cohesion):

| Tầng | Thành phần đại diện | Trách nhiệm chính |
| :--- | :--- | :--- |
| **1. Contracts & Data Layer** | `IWeapon`, `IEnemy`, `IDamageable`, `WeaponInfo`, `Indestructible` | Định nghĩa giao diện giao tiếp trừu tượng, cấu trúc dữ liệu `ScriptableObject` và Marker Component. |
| **2. Gameplay Actors Layer** | `PlayerController`, `PlayerHealth`, `ActiveWeapon`, `PlayerCombat`, `Bow`, `Staff`, `EnemyAI`, `EnemyPathfinding`, `EnemyHealth`, `Slime`, `Shooter`, `Grape` | Xử lý vòng lặp điều khiển, hành vi AI, chiến đấu, vật lý `Rigidbody2D` và sinh đạn/laser. |
| **3. Shared Systems Layer** | `EconomyManager`, `PickupSpawner`, `Pickup`, `Knockback`, `Flash`, `SpriteFade`, `Destructible` | Các dịch vụ và hiệu ứng dùng chung (tiền tệ, rơi vật phẩm, đẩy lùi, nháy sáng khi trúng đòn, mờ dần). |
| **4. Presentation (UI) Layer** | `MainMenuController`, `PauseMenuController`, `GameEndController`, `PlayerHUD`, `ActiveInventory`, `InventorySlot` | Hiển thị giao diện, điều hướng Scene và lắng nghe sự kiện từ tầng Gameplay. |

---

## 3. Phân tích Design Patterns & Nguyên lý OOP

### 3.1. Strategy & Polymorphism qua Interface (`IWeapon`, `IEnemy`, `IDamageable`)
- **`IWeapon` (`Attack()`, `GetWeaponInfo()`)**:
  - Được triển khai bởi 3 lớp: `PlayerCombat` (Kiếm cận chiến), `Bow` (Bắn tên), `Staff` (Bắn tia Laser).
  - Lớp `ActiveWeapon` chỉ giữ tham chiếu `MonoBehaviour CurrentActiveWeapon` và ép kiểu sang `IWeapon` để gọi `Attack()`. Nhờ đó, **thêm vũ khí mới không cần sửa code của `ActiveWeapon` hay `ActiveInventory`** (đạt **Open/Closed Principle**).
- **`IEnemy` (`Attack()`)**:
  - Được triển khai bởi `Slime` (đánh vòng tròn `OverlapCircleAll` + va chạm thân), `Shooter` (Ghost bắn chùm đạn hình nón theo Coroutine), và `Grape` (ném đạn cầu vồng qua Animation Event).
  - `EnemyAI` điều khiển trạng thái chung nhưng ủy quyền hoàn toàn cách ra đòn cho `IEnemy`.
- **`IDamageable` (`TakeDamage(int amount, Vector2 hitDirection)`)**:
  - Chuẩn hóa cơ chế nhận sát thương cho cả `PlayerHealth` và `EnemyHealth`.
  - Các nguồn sát thương (`MeleeHitbox`, `Projectile`, `MagicLaser`, `Slime`, `GrapeLandSplatter`) chỉ cần tìm `IDamageable` trên đối tượng va chạm qua `GetComponentsInParent<MonoBehaviour>()`, kết hợp bộ lọc phe (`EnemyAI` / `PlayerHealth` / `isEnemyProjectile`) để tránh đánh nhầm đồng minh hoặc tự gây sát thương lên chính mình.

### 3.2. Observer Pattern — Tách biệt Gameplay Logic và UI (`event Action`)
Toàn bộ hệ thống UI **không được tham chiếu trực tiếp** từ bên trong logic nhân vật hay quái vật. Giao tiếp diễn ra một chiều thông qua C# Events:
- `PlayerHealth`: phát `event Action<int, int> OnHealthChanged` (khi khởi tạo, mất máu, hồi máu) và `event Action OnPlayerDied`.
- `EconomyManager`: phát `event Action<int> OnGoldChanged`.
- `EnemyHealth`: phát `static event Action OnAnyEnemyDied` mỗi khi một quái vật bị hạ gục.
- **Lớp lắng nghe**: `PlayerHUD` đăng ký `OnHealthChanged` & `OnGoldChanged`; `GameEndController` đăng ký `OnPlayerDied` & `OnAnyEnemyDied` và hủy đăng ký sạch sẽ trong `OnDestroy()`.
- **Lưu ý thiết kế an toàn**: `PlayerHUD` lưu cache tham chiếu `economyManager` tại `Start()`. Trong `OnDestroy()`, code kiểm tra biến cache thay vì gọi getter `EconomyManager.Instance`, tránh việc Lazy Singleton tự khởi tạo lại `[EconomyManager]` rác khi hủy Scene (nhất là ở những Scene không có Player).

### 3.3. Singleton Pattern (Phân tách Scene-Scoped và Persistent)
Dự án phân biệt rõ 2 nhóm Singleton theo vòng đời:
- **Scene-Scoped Singleton** (`PlayerController.Instance`, `PlayerHealth.Instance`, `ActiveWeapon.Instance`, `ActiveInventory.Instance`): Chỉ tồn tại trong Scene gameplay. Đặc biệt trong `PlayerHealth.Awake()`, nếu phát hiện trùng lặp thì gọi **`Destroy(this)`** (chỉ hủy component thừa, bảo vệ GameObject `Player` không bị xóa nhầm).
- **Persistent Lazy Singleton** (`EconomyManager.Instance`): Gắn trên GameObject độc lập `[EconomyManager]` và gọi `DontDestroyOnLoad(gameObject)` để giữ số vàng khi chuyển Scene, đồng thời cung cấp `ResetGold()` khi người chơi bấm `CHƠI LẠI` hoặc `VỀ MENU`.

### 3.4. Data-Driven Design với `ScriptableObject` (`WeaponInfo`)
- `WeaponInfo` (`[CreateAssetMenu(menuName = "New Weapon")]`) đóng gói dữ liệu: `weaponPrefab`, `weaponCooldown`, `weaponDamage`, `weaponRange`.
- Mỗi `InventorySlot` trên Hotbar giữ một asset `WeaponInfo`. Khi nhấn phím `1/2/3`, `ActiveInventory` đọc dữ liệu từ `WeaponInfo` để khởi tạo prefab vũ khí và cấu hình thời gian hồi chiêu cho `ActiveWeapon`.

### 3.5. Finite State Machine (FSM) & Tách trách nhiệm (SRP) trong Enemy AI
Thay vì viết toàn bộ AI vào một file khổng lồ, hệ thống Enemy tách làm 3 thành phần phối hợp:
1. **`EnemyAI` (Bộ não FSM)**: Quản lý 5 trạng thái `State { Roaming, Chasing, Attacking, Hurt, Dead }`, đo khoảng cách tới `PlayerController.Instance` và điều phối Animation (`isWalking`, `Attack`, `Hurt`, `Death`, `isDead`).
2. **`EnemyPathfinding` (Bộ phận di chuyển)**: Nhận vector hướng từ `EnemyAI`, di chuyển bằng `Rigidbody2D.MovePosition`, tự lật `SpriteRenderer.flipX` và tạm dừng khi `Knockback.GettingKnockedBack == true`.
3. **`IEnemy` (`Slime` / `Shooter` / `Grape`)**: Chỉ chịu trách nhiệm thực thi đòn đánh đặc thù.

### 3.6. Component Composition & Marker Pattern
- Các hiệu ứng như `Knockback` (đẩy lùi bằng `AddForce(..., ForceMode2D.Impulse)`), `Flash` (đổi material/màu nháy khi trúng đòn), `SpriteFade` (mờ dần rồi `Destroy`), `PickupSpawner` (rơi đồ ngẫu nhiên) được tách thành **Component độc lập** có thể gắn chung cho cả Player, Enemy lẫn vật thể môi trường (`Destructible`).
- `Indestructible` áp dụng **Marker Interface / Marker Component Pattern** (class rỗng) giúp `Projectile` và `MagicLaser` nhận biết nhanh vật cản cứng (tường, tảng đá) để dừng lại.

---

## 4. Sơ đồ Quan hệ Class (`classDiagram`)

```mermaid
classDiagram
    direction TB

    class IWeapon {
        <<interface>>
        +Attack() void
        +GetWeaponInfo() WeaponInfo
    }

    class IEnemy {
        <<interface>>
        +Attack() void
    }

    class IDamageable {
        <<interface>>
        +TakeDamage(int amount, Vector2 hitDirection) void
    }

    class WeaponInfo {
        <<ScriptableObject>>
        +GameObject weaponPrefab
        +float weaponCooldown
        +int weaponDamage
        +float weaponRange
    }

    class PlayerController {
        +Instance$ PlayerController
        +CurrentMovement Vector2
        +SetDashLocked(bool locked) void
    }

    class PlayerHealth {
        +Instance$ PlayerHealth
        +CurrentHealth int
        +MaxHealth int
        +event OnHealthChanged
        +event OnPlayerDied
        +TakeDamage(int, Vector2) void
        +HealPlayer(int amount) void
    }

    class ActiveWeapon {
        +Instance$ ActiveWeapon
        +CurrentActiveWeapon MonoBehaviour
        +NewWeapon(MonoBehaviour) void
        +WeaponNull() void
    }

    class PlayerCombat {
        +Attack() void
        +GetWeaponInfo() WeaponInfo
        +SetSwordActive(bool) void
    }

    class Bow {
        +Attack() void
        +GetWeaponInfo() WeaponInfo
    }

    class Staff {
        +Attack() void
        +GetWeaponInfo() WeaponInfo
    }

    class MeleeHitbox {
        +Strike(Vector2 direction) void
    }

    class Projectile {
        +UpdateProjectileRange(float) void
        +UpdateMoveSpeed(float) void
        +SetDamage(int) void
    }

    class MagicLaser {
        +Initialize(float range, int dmg) void
    }

    class EnemyAI {
        +CurrentState State
        +OnHurt() void
        +OnDeath() void
    }

    class EnemyPathfinding {
        +MoveTo(Vector2 direction) void
        +StopMoving() void
    }

    class EnemyHealth {
        +event OnAnyEnemyDied$
        +IsDead bool
        +TakeDamage(int, Vector2) void
    }

    class Slime {
        +Attack() void
    }

    class Shooter {
        +Attack() void
    }

    class Grape {
        +Attack() void
        +SpawnProjectileAnimEvent() void
    }

    class GrapeProjectile
    class GrapeLandSplatter

    class PickupSpawner {
        +DropItems() void
    }

    class Pickup {
        +SetAmount(int value) void
    }

    class EconomyManager {
        +Instance$ EconomyManager
        +CurrentGold int
        +event OnGoldChanged
        +AddGold(int) void
        +ResetGold() void
    }

    class ActiveInventory {
        +Instance$ ActiveInventory
        +EquipStartingWeapon() void
    }

    class InventorySlot {
        +GetWeaponInfo() WeaponInfo
    }

    class PlayerHUD
    class PauseMenuController
    class GameEndController {
        +IsGameEnded$ bool
        +ShowVictory() void
        +ShowGameOver() void
    }

    IWeapon <|.. PlayerCombat
    IWeapon <|.. Bow
    IWeapon <|.. Staff

    IEnemy <|.. Slime
    IEnemy <|.. Shooter
    IEnemy <|.. Grape

    IDamageable <|.. PlayerHealth
    IDamageable <|.. EnemyHealth

    ActiveInventory --> InventorySlot : reads
    InventorySlot --> WeaponInfo : holds
    ActiveInventory --> ActiveWeapon : equips
    ActiveWeapon --> IWeapon : invokes

    PlayerCombat --> MeleeHitbox : triggers
    PlayerCombat --> PlayerController : locks dash
    Bow --> Projectile : spawns
    Staff --> MagicLaser : spawns
    MeleeHitbox ..> IDamageable : damages
    Projectile ..> IDamageable : damages
    MagicLaser ..> IDamageable : damages

    EnemyAI --> EnemyPathfinding : moves via
    EnemyAI --> IEnemy : attacks via
    EnemyHealth --> EnemyAI : notifies Hurt/Death
    EnemyHealth --> PickupSpawner : triggers drop
    Shooter --> Projectile : spawns burst
    Grape --> GrapeProjectile : anim event spawns
    GrapeProjectile --> GrapeLandSplatter : spawns on land
    GrapeLandSplatter ..> PlayerHealth : damages

    PickupSpawner --> Pickup : spawns
    Pickup --> EconomyManager : AddGold
    Pickup --> PlayerHealth : HealPlayer

    PlayerHUD ..> PlayerHealth : subscribes OnHealthChanged
    PlayerHUD ..> EconomyManager : subscribes OnGoldChanged
    GameEndController ..> EnemyHealth : subscribes OnAnyEnemyDied
    GameEndController ..> PlayerHealth : subscribes OnPlayerDied
    PauseMenuController ..> GameEndController : checks IsGameEnded
```

---

## 5. Điểm nhấn Gợi ý khi Thuyết trình trước Hội đồng

1. **Tại sao dùng `IWeapon` thay vì viết chung vào `PlayerCombat`?**
   -> Tránh phình to class (God Class). Khi thêm Cung (`Bow`) và Gậy (`Staff`), `ActiveWeapon` không phải sửa một dòng logic gọi đòn đánh nào.
2. **Tại sao tách `EnemyAI` và `EnemyPathfinding` riêng khỏi `Slime`/`Shooter`/`Grape`?**
   -> Áp dụng **Single Responsibility** và **Strategy Pattern**: 3 loại quái dùng chung hệ thống tuần tra, đuổi bắt, bị thương, đẩy lùi và rơi đồ; chỉ khác nhau đúng chiến thuật `Attack()`.
3. **Cách xử lý đồng bộ UI & Trạng thái game khi Pause / EndGame?**
   -> UI giao tiếp thụ động qua `event Action` (`OnHealthChanged`, `OnGoldChanged`, `OnAnyEnemyDied`, `OnPlayerDied`). Hiệu ứng popup Chiến thắng/Thua dùng `Time.unscaledDeltaTime` nên vẫn nảy mượt dù `Time.timeScale = 0f`, và có cờ `GameEndController.IsGameEnded` ngăn không cho bật `PausePanel` đè lên màn hình kết thúc.
