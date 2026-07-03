# Bamboo Basketball Vertical Slice Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or execute this plan task-by-task with verification after each task.

**Goal:** Rebuild the first playable slice into a real basketball half-court set inside the `BambooForestCourt` theme, with visible player/AI presence and touch feedback that proves the game is playable.

**Architecture:** Keep competitive rules separated from presentation. `CourtSpec` stores real basketball court dimensions, `PlannedActionPreview` converts drag intent into a world-space shot target, `BasketballTrainingController` owns first-person training flow, and `GuchaoProjectBootstrapper` only builds the current prototype scene.

**Tech Stack:** Unity 6000.5, built-in render pipeline, C# runtime/editor scripts, Unity UI, editor batch smoke tests.

---

### Task 1: Real Court Geometry

**Files:**
- Create: `Assets/_Guchao/Scripts/Rules/BasketballCourtSpec.cs`
- Modify: `Assets/_Guchao/Scripts/Editor/GuchaoProjectBootstrapper.cs`

- [ ] Add FIBA-aligned dimensions using `1 Unity unit = 1 meter`.
- [ ] Rebuild `BasketballTraining.unity` as a 15m x 14m half-court with endline, sidelines, center line, free throw line, lane, restricted arc, three-point arc, 3.05m hoop, and 1.8m x 1.05m backboard.

### Task 2: Playable First-Person Input

**Files:**
- Modify: `Assets/_Guchao/Scripts/Gameplay/PlannedActionPreview.cs`
- Modify: `Assets/_Guchao/Scripts/Gameplay/BasketballTrainingController.cs`

- [ ] Use the player's real world position as the shot start instead of the finger start position.
- [ ] Ignore UI touches for planning so the confirm button cannot wipe the pending shot.
- [ ] Show a visible arc, landing marker, valid/invalid color, rule status, and enabled confirm state.

### Task 3: BambooForestCourt Presentation

**Files:**
- Modify: `Assets/_Guchao/Scripts/Editor/GuchaoProjectBootstrapper.cs`

- [ ] Build bamboo poles, bamboo leaves, stone lanterns, bamboo railings, wood hoop structure, and the `竹林轻羽场` world title.
- [ ] Add visible dynamic events for `BambooLeafWhirl` and `TerrainFloatRipple`.
- [ ] Add first-person hands/forearms with basketball outfit cues and a visible AI defender.

### Task 4: Tests And Documentation

**Files:**
- Modify: `Assets/_Guchao/Scripts/Editor/GuchaoSceneSystemsSmokeTests.cs`
- Modify: `Assets/_Guchao/Docs/ARCHITECTURE.md`
- Modify: `Assets/_Guchao/Docs/ITERATION_REPORT.md`

- [ ] Add editor smoke coverage for the rebuilt scene: rule set binding, real hoop height, theme roots, dynamic event roots, player hands, AI defender, and court size.
- [ ] Update docs with the new testing steps and known prototype limits.

### Task 5: Verification

- [ ] Run final validation smoke tests.
- [ ] Run scene preview capture and inspect the resulting PNG.
- [ ] If validation passes, export iOS smoke build again so Xcode can run the updated scene.
