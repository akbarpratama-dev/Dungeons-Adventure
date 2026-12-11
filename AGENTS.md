# Instructions for AI coding agents (Codex, Claude, etc.)

This is a Unity 6000.6.2f1 (URP 2D) project for the game **Dungeon Survivor**.

**Before doing anything, read `GDD.md` in this folder.** It is the single source of truth for story, design, scope, numbers, art rules, and working rules. If anything conflicts with `GDD.md`, follow `GDD.md`.

Hard rules:
- Work on the next unfinished milestone in `GDD.md` section 17 unless the user asks for something else.
- Never add features listed as out of scope in `GDD.md` section 2.2.
- Regular enemies are **Slime** (Dash Ram: wind-up where the Slime shakes hard (no floor line), then a straight locked-direction dash; it does NOT jump) **Goblin Swordsman** (melee: raise sword telegraph, then one locked-direction slash), and **Goblin Mage** (ranged Nyr Bolt projectile).
- Every enemy attack follows Telegraph -> Attack -> Recovery and costs the player 1 Heart. Touching an enemy body deals no damage.
- Player damage goes only through `PlayerHealth.TakeHit(Transform)`; enemy damage only through `EnemyHealth.TakeDamage`.
- Use the Input System (`Assets/Scripts/Player/Player Controls.inputactions`), not the legacy `Input` class.
- Expose all tuning values with `[SerializeField]`.
- Keep `.meta` files with their assets; never delete or regenerate existing `.meta` files.
- `Assets/Scenes/DungeonKastel.unity` is the only gameplay scene (SampleScene was removed). Prefer prefabs; edit the scene only when the task requires it.
- Sprite import: PPU 16, Point filter, no compression, no mipmaps, Clamp. Human characters use 64x64 frames.
- Keep code identifiers in English; comments and UI text may be Indonesian.
- When a milestone is done, update the checklist and status table in `GDD.md` sections 15 and 16.
