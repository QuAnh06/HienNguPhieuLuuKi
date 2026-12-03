# AGENTS.md

Unity 6 (`6000.6.9f1`) 2D combat prototype. URP 2D, new Input System. Build settings: `Assets/Scenes/MainMenu.unity` (index 0) -> `Assets/Scenes/SampleScene.unity` (index 1).

## Verify
- No CLI build/test/lint and no test suite. Verify by opening the editor, entering Play Mode, and watching `Logs/Editor.log` for errors.
- Editor: `& "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe" -projectPath "D:\Game2D\Game2DCombat"`
- `.csproj`/`.sln` are Unity-generated and gitignored. Do not edit or commit them.
- Only the new Input System is enabled (`activeInputHandler: 1`); legacy `Input.*` APIs will not work.

## Code map
- `Assets/Scripts/**` compiles into `Assembly-CSharp` (only `Assets/Welcome` has an asmdef). Editor-only code must live in `Assets/Editor/**` (`Assembly-CSharp-Editor`).
- Player: `PlayerController` (singleton, input/movement) + `PlayerCombat` (implements `IWeapon`, attack/dash) + `PlayerHealth`, with `MeleeHitbox`, `ActiveWeapon`.
- Weapons & Combat: `IWeapon.Attack()`, `WeaponInfo` (ScriptableObject), `Bow`, `Staff`, `Projectile` (Arrow), `MagicLaser`, `Indestructible`, `SpriteFade`.
- UI & Inventory: `MainMenuController`, `MenuButtonHover`, `PauseMenuController`, `GameEndController`, `PlayerHUD` (Health Slider 7 HP, Gold counter `000` D3), `EconomyManager` (DontDestroyOnLoad), `ActiveInventory` (3-slot Hotbar, keys 1/2/3), `InventorySlot`.
- Drops & Pickups: `Pickup` (Gold, Heart, magnetic attraction), `PickupSpawner` (attached to BlueSlime & Ghost).
- Enemies: `EnemyAI` (Roaming/Chasing/Attacking/Hurt/Dead) + `EnemyPathfinding` + `Slime : IEnemy` + `Shooter : IEnemy` + `GhostVisual` + `EnemyHealth`.
- Shared: `Knockback`, `Flash`. Contracts: `IDamageable.TakeDamage(int amount, Vector2 hitDirection)`, `IEnemy.Attack()`, `IWeapon`.
- Hit detection finds `IDamageable` via `GetComponentsInParent<MonoBehaviour>()`; enemies are excluded via `GetComponentInParent<EnemyAI>()`. Code resolves the player through `PlayerController.Instance`/`GetComponent`, not tags.
- Tags, layers and sorting layers are default (`Default` only), and `LayerMask` fields default to everything. Keep new sprites on `Default`; 2.5D depth is `sortingOrder = -y*10` plus camera custom-axis sort.

## Do not edit generated files
- `Assets/Scripts/Player/Player Controls.cs` is generated from `Assets/Scripts/Player/Player Controls.inputactions` (the header's path is stale). Change the `.inputactions` asset, not the `.cs`.
- `.meta` files carry GUIDs referenced by scenes/prefabs. Create/move/rename/delete assets through Unity so GUIDs stay consistent.

## Editor menu tools (code-driven, destructive)
- `Tools/Build Interactive RPG Map` (`MapSetup.cs`) rebuilds `ForestMap`: deletes all children except `ForestGround`, recreates props/colliders/sunbeams, and overwrites camera settings.
- `Tools/Setup Blue Slime` (`SlimeSetup.cs`) regenerates clips/controller/prefab, deletes existing `Enemies` children, respawns slimes, and adds `Knockback`/`Flash`/`PlayerHealth` to the Player.
- `Tools/Setup Weapons and Hotbar` (`WeaponInventorySetup.cs`) builds WeaponInfo SOs, animators, prefabs (Bow, Staff, Arrow, MagicLaser), attaches ActiveWeapon and creates Canvas Hotbar 1-2-3.
- `Tools/Setup Ghost in Scene 2` (`GhostSetup.cs`) builds Ghost & GhostBullet prefabs, places 2 Ghost enemy instances into `Sample Scene 2.unity`.
- `Tools/Setup Health and Drops System` (`HealthAndEconomySetup.cs`) builds HeartPickup/GoldCoin prefabs, PlayerHUD prefab, syncs Player 7 HP & CapsuleCollider2D, and links PickupSpawner to enemies.
- `Tools/Setup Visuals and Death System` (`AnimationAndVisualsSetup.cs`) builds Player_Hit animation & Hurt transition, tunes Coin/Heart sizes and adds HeartVisual.
- `Tools/Setup Main Menu Scene` (`MainMenuSetup.cs`) builds `Assets/Scenes/MainMenu.unity` with TitleBanner, Play/Guide buttons, GuidePanel modal, and updates Build Settings.
- `Tools/Setup Pause Menu` (`PauseMenuSetup.cs`) builds `Assets/Prefabs/UI/PauseCanvas.prefab` (Top-Right `||` Sliced button + PausePanel Alpha 180) and places it in `SampleScene.unity`.
- `Tools/Setup EndGame Screens` (`EndGameSetup.cs`) builds `Assets/Prefabs/UI/EndGameCanvas.prefab` (`VictoryPanel` + `GameOverPanel` with HeaderRibbon & bounce popup) and places it in `SampleScene.unity`.
- `Tools/Capture Scene View` (`CaptureHelper.cs`) writes to a hardcoded absolute path under `C:\Users\Laptop\.gemini\...`; update it before relying on it.

## Conventions
- Unity 6 API: `Rigidbody2D.linearVelocity`/`linearDamping` (not `velocity`/`drag`), `FindAnyObjectByType`.
- Expose inspector tuning via `[SerializeField] private` + `[Header]`; null-guard optional components as existing code does.
- Animator params: Player `moveX`/`moveY`, `Hurt`; Slime `isWalking`, `Attack`, `Hurt`, `Death`, `isDead`; Bow `Fire`; Staff `Attack`.
- `.agents/agents/{csharp-coder,unity-artist}.md` hold Vietnamese subagent prompts; keep them in sync if roles change.

## Maintenance & Multi-Agent Rules
- Auto-update: Update this `AGENTS.md` whenever folder architecture, core interfaces (`IDamageable`, `IEnemy`), Animator parameters, or Editor tools change. Keep the total file under 200 lines.
- Multi-agent file ownership: When running multiple agents in parallel, assign distinct scripts/folders per agent; never let two agents edit the same `.unity` scene or `.prefab` file simultaneously.

## Current Progress
- Health bar UI (7 HP, Heart icon, Slider), Gold Counter (`000`), Player damage & Hurt animation, Death sequence (disappears + scene reload), gentle pickup magnet, spinning Gold Coin (scale 0.7) & pulsating Heart (scale 0.85, HeartVisual) completed and verified in Play Mode with 0 errors.
- Main Menu (`Assets/Scenes/MainMenu.unity`, index 0) with "FOREST QUEST" banner, "CHƠI" -> `SampleScene`, "HƯỚNG DẪN" -> `GuidePanel` modal (controls + quest + "ĐÓNG") completed and verified in Play Mode with 0 errors.
- Pause Menu (`Assets/Prefabs/UI/PauseCanvas.prefab` in `SampleScene`, SortingOrder 100) with Top-Right `||` Sliced button, PausePanel (Alpha 180), and Resume/Restart/Exit buttons completed and verified in Play Mode with 0 errors.
- EndGame Screens (`Assets/Prefabs/UI/EndGameCanvas.prefab` in `SampleScene`, SortingOrder 110) with `VictoryPanel` (all enemies defeated) and `GameOverPanel` (player death), HeaderRibbon, unscaled bounce popup, and Restart/Menu buttons completed and verified in Play Mode with 0 errors.
