# Rhythm combo HUD — 2026-10-24

Implementation baseline: `c11bc50`, pushed to `origin/main` before this change.

- Small COMBO label, large white/cyan number, no panel background; shown on every stage after a success.
- Each success triggers a 0.18-second number bounce. FEVER turns the number gold and emits 10 stars on entry, then 6 on each success. Stars are pooled and expire after 0.6 seconds.
- Miss/revive clears stars and fades the number out. Pause freezes animation; retry clears previous feedback. Score rules and FEVER thresholds are unchanged.

## Validation

- Unity 6000.3.10f1 compilation: passed. Existing `GooglePlayReleaseSetup.cs` obsolete API warning remains.
- EditMode: 112 passed, 0 failed (`../SortingThemes/Tests/rhythm-combo-editmode-20261024.xml`).
- PlayMode: 81 passed, 0 failed (`../SortingThemes/Tests/rhythm-combo-playmode-20261024.xml`), including three new combo tests.
- Existing layout matrix: 51 captures, 0 failures (`Regression/layout-validation.md`).
- Combo screenshots: four states × three device profiles, all passed (`Captures/layout-validation.md`). Other theme-flow captures in that report were produced by the full PlayMode suite.
- Final Unity error log: no errors.

Start with `Captures/Combo_FeverBurst_Android_1080x1920.png` and `Captures/Combo_Normal_iPhone_1170x2532.png`. The four-digit image uses a presentation-only score state to check long counts; normal and FEVER images come from real gameplay input.

The screenshot helper temporarily disables desktop letterboxing while rendering portrait textures and restores it afterward. Runtime camera behavior is unchanged. Generated PNG/XML evidence remains local under the existing ignore rules.

## Combo scoring — 2026-10-27

Each successful hit adds one base point per 10 current combo, capped at +10: 10 combo awards 11 points, 50 awards 15, and 100+ awards 20. Express and FEVER multiply this base independently. A miss or continue resets the bonus; maximum combo remains recorded. The HUD shows `COMBO x1.1` through `COMBO x2.0` while the bonus is active.

Compilation passed with no errors or warnings. All 126 EditMode cases passed. The full PlayMode run passed 78 of 82 cases; three old 120-point expectations were updated to 123 and passed on focused rerun, and the new scoring test passed after respecting the existing 80ms input cooldown and 180ms post-miss guard. Thus all 82 unique PlayMode cases have a passing latest result. Original runs remain under `../SortingThemes/Tests/combo-score-*-20261027.xml`; the per-case aggregate is `../../QAOutput/ComboScore20261027/validation-summary.json`.

The new multiplier capture passed layout checks at all three device profiles; see `../../QAOutput/ComboScore20261027/Captures/Combo_ScoreBonus_Android_1080x1920.png`. Generated font and tracked miss-boundary captures were restored after testing. No scene or prefab was edited for this scoring change.
