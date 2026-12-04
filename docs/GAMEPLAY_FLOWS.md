# Luồng Hoạt động Gameplay — Game 2D Action RPG (`Game2DCombat`)

> Tài liệu mô tả 4 luồng xử lý cốt lõi từ lúc nhận Input đến khi cập nhật vật lý, AI, kinh tế và giao diện UI trong `Assets/Scripts/`.

---

## 1. Luồng Chiến đấu & Đổi Vũ khí (`Sword`, `Bow`, `Staff / MagicLaser`)

### 1.1. Cơ chế Đổi Vũ khí qua Hotbar (`1 - 2 - 3`) & Điều phối Đòn đánh
1. Người chơi nhấn phím `1`, `2`, hoặc `3` -> `ActiveInventory` nhận sự kiện `playerControls.Inventory.Keyboard.performed` -> gọi `ToggleActiveHighlight(index)`.
2. `ActiveInventory.ChangeActiveWeapon()` đọc `WeaponInfo` từ `InventorySlot`:
   - Nếu chuyển từ vũ khí phụ (`Bow` / `Staff`) sang slot khác: `Destroy` GameObject vũ khí cũ đang gắn dưới `ActiveWeapon`.
   - **Slot 0 (Sword)**: Không spawn prefab mới mà tái sử dụng component `PlayerCombat` gắn sẵn trên `Player`, gọi `ActiveWeapon.NewWeapon(sword)` và bật `SwordVisual`.
   - **Slot 1 / 2 (Bow / Staff)**: `Instantiate(info.weaponPrefab, ActiveWeapon.Instance.transform)` rồi gọi `ActiveWeapon.NewWeapon(mb)` (tự động ẩn `SwordVisual`).
3. Khi giữ/nhấn chuột trái (`Combat.Attack`), `ActiveWeapon.Update()` kiểm tra:
   - Không chạy khi `Time.timeScale == 0f` (đang Pause / EndGame).
   - Không chạy khi con trỏ đang bấm lên UI (`EventSystem.current.IsPointerOverGameObject()`).
   - Nếu hết hồi chiêu (`!isAttacking`), gọi `AttackCooldown()` (theo `WeaponInfo.weaponCooldown`) và kích hoạt đa hình `(CurrentActiveWeapon as IWeapon)?.Attack()`.

```mermaid
sequenceDiagram
    actor Player
    participant AI as ActiveInventory
    participant AW as ActiveWeapon
    participant W as IWeapon (Sword/Bow/Staff)
    participant P as Projectile / MagicLaser / MeleeHitbox
    participant T as IDamageable (EnemyHealth)

    Note over Player,AW: 1. Đổi vũ khí (Phím 1 / 2 / 3)
    Player->>AI: Nhấn phím 1..3
    AI->>AI: ToggleActiveHighlight() + đọc WeaponInfo từ InventorySlot
    alt Slot 0 (Sword)
        AI->>AW: NewWeapon(PlayerCombat)
    else Slot 1..2 (Bow / Staff)
        AI->>AW: Destroy vũ khí cũ -> Instantiate prefab -> NewWeapon(Bow/Staff)
    end

    Note over Player,T: 2. Tấn công (Chuột trái)
    Player->>AW: Combat.Attack (không pause & không bấm UI)
    AW->>AW: Kiểm tra cooldown -> AttackCooldown()
    AW->>W: Attack()

    alt Sword (PlayerCombat)
        W->>W: StartCoroutine(SwordSwing) xen kẽ chém xuống/lên
        W->>P: hitDelay (0.10s) -> MeleeHitbox.Strike(facing)
        P->>P: Physics2D.OverlapBoxAll() + lọc hitThisSwing
        P->>T: TakeDamage(damage, direction)
    else Bow
        W->>W: Animator Trigger "Fire"
        W->>P: Instantiate Arrow (Projectile) hướng theo chuột
        P->>P: Bay theo transform.right trong Update()
        alt Chạm Indestructible / Hết range
            P->>P: Destroy(Arrow)
        else Chạm Enemy (isEnemyProjectile == false && hitsPlayer == false)
            P->>T: TakeDamage(damage, transform.right) -> Destroy
        end
    else Staff
        W->>W: Animator Trigger "Attack"
        W->>P: Instantiate MagicLaser -> Initialize(range, dmg)
        P->>P: LaserFaceMouse() + GrowRoutine() giãn chiều dài & CapsuleCollider2D
        P->>T: OnTriggerStay2D (loại trừ Player) -> alreadyHit.Add() -> TakeDamage()
        P->>P: SpriteFade.SlowFadeRoutine() mờ dần rồi tự hủy
    end
```

### 1.2. Cơ chế Lướt (Dash) trong `PlayerCombat`
- Nhấn `Space` hoặc `Mouse Right` -> `TryDash()` (cooldown `0.65s`).
- Khóa di chuyển thường qua `PlayerController.SetDashLocked(true)`, áp vận tốc `dashSpeed = 10f` trong `dashDuration = 0.14s` theo hướng đang đi (hoặc hướng nhìn nếu đứng yên).
- Mỗi `0.045s` gọi `SpawnDashGhost()` tạo GameObject `DashAfterimage` lưu lại khung hình hiện tại mờ dần trong `0.18s`.

---

## 2. Luồng AI Kẻ địch & Cơ chế Tấn công (`Slime`, `Ghost`, `Grape`)

### 2.1. Máy trạng thái `EnemyAI` (FSM) & Di chuyển (`EnemyPathfinding`)
- **Mặc định (`Roaming`)**: Ngẫu nhiên chọn vector `roamDirection` mỗi `roamChangeInterval`, di chuyển qua `EnemyPathfinding.MoveTo()` và bật Animator `isWalking = true`.
- **Phát hiện (`Chasing`)**: Khi khoảng cách tới `PlayerController.Instance` $\le$ `detectionRange`, chuyển sang `Chasing` và bám đuổi hướng Player. Nếu Player chạy xa hơn `detectionRange * 1.4f`, quay lại `Roaming`.
- **Tấn công (`Attacking`)**: Khi khoảng cách $\le$ `attackRange`, dừng di chuyển (`StopMoving()`, `isWalking = false`), chạy `AttackRoutine()` gọi `enemyCombat.Attack()` (qua `IEnemy`), bật trigger `"Attack"`, chờ hết `attackCooldown` rồi chuyển lại `Chasing`.
- **Bị thương (`Hurt`) & Chết (`Dead`)**: `EnemyHealth` gọi `OnHurt()` (dừng di chuyển `0.35s`, trigger `"Hurt"`) hoặc `OnDeath()` (đặt `isDead = true`, trigger `"Death"`, khóa mọi cập nhật AI).

```mermaid
flowchart TD
    Start((Spawn)) --> Roaming["State: Roaming\nTuần tra ngẫu nhiên"]
    Roaming -->|"dist <= detectionRange"| Chasing["State: Chasing\nĐuổi theo Player"]
    Chasing -->|"dist > detectionRange * 1.4"| Roaming
    Chasing -->|"dist <= attackRange"| Attacking["State: Attacking\nDừng đi & gọi IEnemy.Attack()"]
    Attacking -->|"Hết attackCooldown / Player rời tầm"| Chasing

    Roaming & Chasing & Attacking -->|"EnemyHealth.OnHurt()"| Hurt["State: Hurt\nDừng 0.35s + Trigger Hurt"]
    Hurt -->|"Sau 0.35s & còn sống"| Chasing

    Roaming & Chasing & Attacking & Hurt -->|"EnemyHealth.OnDeath()"| Dead["State: Dead\nisDead = true + Trigger Death"]

    Attacking --> Branch{Loại IEnemy}
    Branch -->|Slime| S["OverlapCircleAll + OnCollisionStay2D\nGây sát thương cận chiến"]
    Branch -->|Ghost / Shooter| G["ShootRoutine()\nBắn burstCount loạt đạn hình nón\nHỗ trợ stagger + oscillate"]
    Branch -->|Grape| Gr["Animator Attack -> Frame 3 Event\nSpawnProjectileAnimEvent()"]

    Gr --> Arc["GrapeProjectile\nBay cong Parabol AnimationCurve + Bóng mặt đất"]
    Arc -->|"Chạm đất endPos"| Splatter["GrapeLandSplatter\nTrigger gây 1 damage trong 0.2s -> SpriteFade"]
```

### 2.2. Chi tiết 3 Cơ chế Tấn công Đặc thù
1. **BlueSlime (`Slime`)**:
   - Đánh cận chiến qua `Physics2D.OverlapCircleAll` khi vào `Attack()`, đồng thời có `OnCollisionStay2D` gây sát thương ngay khi thân Slime chạm `PlayerController`. Lọc bỏ mọi collider có `EnemyAI` để không đánh nhầm quái khác.
2. **Ghost (`Shooter` + `GhostVisual`)**:
   - `GhostVisual` xử lý lơ lửng hình sin (`hoverFrequency = 2.5`, `hoverAmplitude = 0.08`) và lật `flipX` nhìn về Player.
   - `Shooter.ShootRoutine()`:
     - Tính góc nón quét trong `TargetConeOfInfluence()` dựa trên `angleSpread` (`70°`) và `projectilesPerBurst` (`8`).
     - Với `stagger = true`, mỗi viên đạn bắn lệch nhau `timeBetweenBursts / projectilesPerBurst`.
     - Với `oscillate = true`, loạt đạn chẵn quét từ trái sang phải, loạt lẻ đảo ngược `angleStep *= -1` tạo thành dải sóng đạn linh hồn uốn lượn (`Projectile` với `isEnemyProjectile = true`).
3. **Grape (`Grape` + `GrapeProjectile` + `GrapeLandSplatter`)**:
   - `Grape.Attack()` bật Trigger `"Attack"` và lật hướng về Player.
   - Tại frame 3 của `Grape_Attack.anim`, **Animation Event** gọi `SpawnProjectileAnimEvent()` sinh ra `GrapeProjectile`.
   - `GrapeProjectile` chốt vị trí đích `targetPos` tại thời điểm bắn, chạy đồng thời 2 Coroutine:
     - `ProjectileCurveRoutine()`: Nội suy vị trí ngang `Vector2.Lerp(startPos, endPos, linearT)` cộng độ cao `animCurve.Evaluate(linearT) * heightY` tạo đường bay cầu vồng.
     - `MoveShadowRoutine()`: Di chuyển bóng `GrapeShadow` theo đường thẳng trên mặt đất tới `endPos`.
   - Khi chạm đất (`linearT == 1`): Hủy đạn + bóng, sinh `GrapeSplatter` (`GrapeLandSplatter`) bật Collider Trigger gây `1` sát thương trong `0.2s` rồi tắt Collider (`DisableCollider`) và mờ dần bằng `SpriteFade.SlowFadeRoutine()`.

---

## 3. Luồng Sinh tồn, Rơi đồ & Kinh tế (`Health`, `Pickup`, `Economy`, `HUD`)

```mermaid
sequenceDiagram
    actor Source as Enemy / Trap
    participant PH as PlayerHealth
    participant EH as EnemyHealth
    participant PS as PickupSpawner
    participant P as Pickup (Gold/Heart)
    participant EM as EconomyManager
    participant HUD as PlayerHUD

    Note over Source,HUD: A. Player nhận sát thương
    Source->>PH: TakeDamage(amount, hitDirection)
    alt canTakeDamage && !isDead
        PH->>PH: canTakeDamage = false, currentHealth -= amount
        PH->>PH: Knockback.GetKnockedBack + Flash + Animator "Hurt"
        PH-->>HUD: OnHealthChanged(currentHealth, maxHealth)
        HUD->>HUD: Cập nhật Health Slider
        alt currentHealth <= 0
            PH->>PH: Die(): Khóa Input/Collider -> ẩn Player -> OnPlayerDied
        else Còn máu
            PH->>PH: DamageRecoveryRoutine (i-frame 0.6s)
        end
    end

    Note over EH,HUD: B. Hạ gục quái -> Rơi đồ -> Nhặt -> Cập nhật HUD
    Player->>EH: TakeDamage(damage, hitDir)
    EH->>EH: Knockback + Flash + EnemyAI.OnHurt()
    alt currentHealth <= 0
        EH->>EH: Die(): Tắt Collider + OnDeath() + OnAnyEnemyDied
        EH->>PS: DropItems()
        PS->>PS: Roll 1..100 (30% Heart nếu chưa full HP / 50% Gold 1-3 / 20% trống)
        PS->>P: Instantiate Gold Coin hoặc HeartPickup
        P->>P: AnimCurveSpawnRoutine (0.5s) -> Chờ magnetDelay (0.5s)
        P->>P: Hút mượt về Player nếu dist < 2.5m
        alt Nhặt Gold
            P->>EM: AddGold(amount)
            EM-->>HUD: OnGoldChanged(CurrentGold)
            HUD->>HUD: Hiển thị format D3 (000..999)
        else Nhặt Heart
            P->>PH: HealPlayer(amount)
            PH-->>HUD: OnHealthChanged(currentHealth, maxHealth)
        end
    end
```

### Quy tắc Chống Bug & An toàn Dữ liệu
- **Chống hút vật phẩm quá nhanh**: `Pickup` có `magnetDelay = 0.5f` và `OnTriggerEnter2D` bỏ qua trong `0.2s` đầu để vật phẩm kịp nhảy parabol ra đất trước khi bị hút.
- **Rơi Tim thông minh**: Nếu người chơi đang đầy máu (`PlayerHealth.Instance.CurrentHealth >= MaxHealth`) mà roll trúng Heart (30%), `PickupSpawner` không sinh Heart thừa.
- **Persistent Gold**: `EconomyManager` dùng `DontDestroyOnLoad` trên GameObject độc lập `[EconomyManager]` và được `PlayerHUD` lưu cache tham chiếu ở `Start()` để không tạo Singleton rác trong `OnDestroy()` khi chuyển sang Scene không có Player.

---

## 4. Luồng Vòng đời Scene & UI (`MainMenu`, `PauseMenu`, `GameEnd`)

```mermaid
flowchart TD
    Boot((Khởi động Game)) --> MM["Scene 0: MainMenu.unity\n(MainMenuController)"]

    MM -->|"Bấm CHƠI"| Play["SceneManager.LoadScene(SampleScene)"]
    MM -->|"Bấm HƯỚNG DẪN"| Guide["Hiện GuidePanel\n(Điều khiển + Nhiệm vụ)"]
    Guide -->|"Bấm ĐÓNG / ESC"| MM

    Play --> S1["Scene 1: SampleScene.unity\nTime.timeScale = 1f, IsGameEnded = false"]

    S1 -->|"Bấm || / ESC\n(khi !IsGameEnded)"| Pause["PauseMenuController.PauseGame()\nTime.timeScale = 0f\nHiện PausePanel (Alpha 180)"]
    Pause -->|"TIẾP TỤC / ESC"| S1
    Pause -->|"CHƠI LẠI"| ResetPlay["Time.timeScale = 1f\nEconomyManager.ResetGold()\nReload SampleScene"]
    Pause -->|"THOÁT"| ResetMenu["Time.timeScale = 1f\nEconomyManager.ResetGold()\nLoad MainMenu"]

    S1 -->|"EnemyHealth.OnAnyEnemyDied\n(Tất cả Enemy.IsDead == true)"| VDelay["Chờ 0.8s Realtime\nIsGameEnded = true"]
    VDelay --> Victory["GameEndController.ShowVictory()\nTime.timeScale = 0f\nHiện VictoryPanel + Bounce Popup"]

    S1 -->|"PlayerHealth.OnPlayerDied"| GameOver["GameEndController.ShowGameOver()\nTime.timeScale = 0f\nHiện GameOverPanel + Bounce Popup"]

    Victory & GameOver -->|"CHƠI LẠI"| ResetPlay
    Victory & GameOver -->|"VỀ MENU"| ResetMenu
    ResetPlay --> S1
    ResetMenu --> MM
```

### Cơ chế Đồng bộ Trạng thái Giữa Các Canvas
1. **Thứ tự hiển thị (Sorting Order)**:
   - `UI Canvas` (Hotbar): `0` -> `PlayerHUD`: `50` -> `PauseCanvas`: `100` -> `EndGameCanvas`: `110`.
   - Khi mở `PausePanel` hoặc `VictoryPanel`/`GameOverPanel`, lớp nền đen mờ che phủ hoàn toàn cả `PlayerHUD` và `Hotbar`.
2. **Chặn Input & Xung đột UI**:
   - `PauseMenuController` kiểm tra `if (GameEndController.IsGameEnded) return;` để phím `Escape` hoặc nút `||` không bật `PausePanel` đè lên màn hình Thắng/Thua.
   - `PlayerController` và `ActiveWeapon` dừng xử lý di chuyển, xoay hướng và tấn công khi `Time.timeScale == 0f`.
3. **Animation Khi Đóng Băng Thời gian**:
   - Hiệu ứng nảy khung gỗ (`0.7 -> 1.05 -> 1.0`) trong `GameEndController.PopScaleRoutine` và bộ đếm trễ chiến thắng dùng **`Time.unscaledDeltaTime`** và **`WaitForSecondsRealtime`**, giúp UI vẫn chuyển động mượt mà ngay cả khi `Time.timeScale = 0f`.
