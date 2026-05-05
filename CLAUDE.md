# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

S&box (Source 2 engine) multiplayer Agar.io clone. C# 14 / .NET 10.0. Host-client networking built into S&box.

## Build & Run

No CLI build commands — S&box editor compiles automatically on save. Two C# projects:
- `Code/bcl_s_project.csproj` — game runtime
- `Editor/bcl_s_project.editor.csproj` — editor tooling

Testing is done via S&box editor's playtest mode (no automated test framework). Start scene: `Assets/scenes/minimal.scene`.

## Architecture

Component-based system on S&box's `GameObject`/`Component` model. All game logic lives in `Code/`.

### Networking Model
- **Host** runs all authoritative logic (physics, collision, absorption). Guard with `IsProxy` check — return early if `IsProxy` is true.
- **Clients** receive synced state via `[Sync]` attributes on properties.
- Physics updates happen in `OnFixedUpdate()` (50 Hz tick), not `OnUpdate()`.

### Core Components

| Component | File | Responsibility |
|-----------|------|----------------|
| `CellMovement` | `Code/Cell/CellMovement.cs` | WASD input → Rigidbody velocity. Speed = `200 / sqrt(mass)` |
| `CellGrowth` | `Code/Cell/CellGrowth.cs` | `[Sync] float Mass` (start 50). Radius = `sqrt(mass / π)`. Scale = `radius * 0.1` |
| `CellAbsorption` | `Code/Cell/CellAbsorption.cs` | Host-only. Absorbs when `selfRadius > otherRadius * 1.15`. Runs `OnFixedUpdate` |
| `FoodSpawner` | `Code/Food/FoodSpawner.cs` | Host-only. Maintains 200 food objects at random positions |
| `FoodPickup` | `Code/Food/FoodPickup.cs` | Marker component on food objects |
| `TopDownCamera` | `Code/Camera/TopDownCamera.cs` | Orthographic, height 800u, follows GameObject tagged "player" |

### Key Parameters (from specs.md)
- Initial mass: 50
- Base speed: 200 (scales inversely with sqrt of mass)
- Absorption threshold: 1.15× radius ratio
- Max food: 200
- Arena: flat plane with BoxCollider bounds
- Rigidbody: Z-locked, no gravity (effective 2D physics)

## Phase 1 Scope

Implemented: movement, growth, absorption, food spawning.  
Out of scope (Phase 1): cell split, power-ups, leaderboard, chat, cosmetics, dedicated server, AI training.  
Full design spec in `specs.md` (Portuguese).

## Code Style

`.editorconfig` enforces: tabs (size 4), CRLF, expression-bodied members, modern C# pattern matching. Global usings (Sandbox, System, LINQ) declared in `Code/Assembly.cs` — no need to repeat them per file.
