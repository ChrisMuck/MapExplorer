# AGENTS.md

Repository-level instructions for AI coding agents working on this project.

These instructions apply to Codex, Claude Code and other coding agents unless a tool-specific file says otherwise.

---

## Required Reading

Before changing gameplay systems, presentation, data formats or architecture, read:

- `docs/kernkonzept.md` — the **single source of truth** for the game concept, presentation, architecture and scope
- `docs/bestandsanalyse.md` — which existing systems are kept, which are rebuilt, and the agreed order of the rebuild

Supporting content:

- `docs/beispielkette_halven.md` — the first mystery chain written out as content

Documents under `docs/archiv/` are superseded. Use them only to look up details of existing code or
data formats. Wherever they disagree with `docs/kernkonzept.md`, the core concept wins. Concept
changes are made only in `docs/kernkonzept.md`.

---

## Core Project Rules

- The project uses **Unity 6.5 + C#**.
- Keep simulation logic separate from Unity presentation.
- Do not hide game rules inside Unity scenes, prefabs, GameObjects, MonoBehaviours, UI scripts or shaders.
- Do not mutate `GameState` directly from UI objects.
- Use commands for player actions.
- Preserve the separation between `WorldState`, `KnowledgeState` and `PlayerNotes`.
- Prefer data-driven content over hardcoded content.
- Keep scope focused on the Vertical Slice defined in `docs/kernkonzept.md`.
- Do not add 4X, city-builder, survival-crafting, conquest or tactical combat mechanics.
- Do not expose objective world truth to the player UI unless it is earned knowledge.
- Important communication and discoveries should have a portrait, scene image or placeholder visual.
- Do not add final art, audio polish or large content libraries before the core loop works.

## Game Rules That Shape Code

These principles from `docs/kernkonzept.md` affect how systems are built:

- **Knowledge unlocks options.** Clever options appear only when the expedition knows something; the UI names the knowledge that unlocked an option.
- **No failure through bad luck.** An expedition fails only through decisions. No randomness decides the expedition's outcomes during play: not at locations, not on travel. The one exception is scouts sent ahead: only when a scout meets a danger on its route (weather, dangerous path, guarded territory) does seeded chance decide how it fares, weighted by its experience (stars 0 to 5), its behaviour and the danger; without a danger it returns on time and unhurt. Location actions have fixed outcomes; different results come from different approaches with different requirements. Hazards such as weather or dangerous paths are part of the world state, are foreseeable through scouts, inhabitants, signs or terrain, and have certain consequences when the player goes anyway (roles may soften them). Randomness never decides the expedition's progress. The world itself may develop with randomness (weather forms and moves, factions take or leave territory, places change over time), always from the world seed and reproducible, and never affecting the expedition without a prior warning it could have noticed.
- **Roles decide what the expedition notices.** A missing role hides an option entirely; it is not shown as locked. Roles announce opportunities through scene text. Options are shown locked with a reason only for missing costs (supplies, medicine) and reputation thresholds.
- **Readable failure.** Nothing is guaranteed, but every faction rule shows itself through something observable, and severe consequences have visible warning signs.
- **Reputation** is derived from faction trust and anger; it is not a separate stored value.
- **Travel** stays tile by tile: each step costs movement points by terrain, and the day ends when they are used up. There is no automatic pathfinding; the player chooses the way. Running out of supplies causes hunger, not instant loss.
- **No fixed number of expeditions.** Pressure comes from a world that changes over time.

---

## Architecture

The project uses three layers:

- `Game.Core`: pure C# simulation and data models
- `Game.App`: commands, controllers and use cases
- `Game.Unity`: Unity scenes, prefabs, MonoBehaviours, UI, input and visuals

Unity presentation code may call the application layer.

`Game.Core` must not depend on Unity.

---

## Core Technical Principles

### Truth / Knowledge / Notes Separation

This separation is mandatory:

```text
WorldState      = objective truth
KnowledgeState  = what the expedition/archive knows
PlayerNotes     = what the player personally marks or assumes
```

Do not collapse these into one map state.

### Command-Based Actions

Player actions flow through commands, for example moving or travelling, sending scouts, ending the
day, inspecting and acting at locations, faction interactions, base actions and starting a new
expedition.

UI objects must send commands. They must not directly implement simulation rules.

### Event Queue

Systems should create events and place them in the event queue.

The UI displays events.

The UI does not own event logic.

---

## Map Presentation Rules

- Hexes are the logical data structure, not the visual style. Do not show permanent hex outlines in normal play; a hex overlay is a debug aid only.
- The map is rendered in low-poly 3D with a fixed tilt and a freely rotatable orthographic camera. Relief is visual only; logical cells stay flat. Do not add terrain height to `Game.Core`.
- The camera never moves on its own; camera rotation is not saved.
- Locations, figures and animals are composed from data (archetype, variant, state, modifiers, knowledge level), not hand-placed scenes.
- Obstacles are line or area objects with state; what the rules block must look blocked. Roads and rivers are traceable lines.
- Faction territories are not shown as coloured areas; factions are recognised by their signs.
- The map shows only what the expedition knows.

---

## UI Work Rules

When changing UI:

- keep the map as the main stage
- do not put simulation rules in Unity UI scripts
- hide options whose role or knowledge requirements are not met; name the knowledge that unlocked an option
- make scout reports, reputation, the main goal and open questions readable
- make marker/note creation fast
- use portraits/images/placeholders for important communication and discoveries
- do not reveal hidden `WorldState` data through debug-like UI unless explicitly in developer mode

---

## Unity Work Rules

Unity-specific scripts may:

- read view models
- display state
- open/close panels
- handle input
- send commands
- instantiate visual prefabs
- resolve visual asset IDs to sprites/prefabs

Unity-specific scripts must not:

- own authoritative game state
- implement core game rules
- directly change faction trust/anger/fear
- directly consume supplies
- directly resolve scout outcomes
- directly resolve event consequences
- reveal hidden `WorldState` data

Use Unity scenes and prefabs as presentation.

Use `GameState` as the source of truth.

---

## Model Selection Policy

Model names and availability change over time. Use the best currently available model in the relevant class, not an outdated hardcoded model name.

Prefer tool aliases where available.

### Recommended Model Classes by Task

| Task | Recommended model class |
|---|---|
| Architecture decisions, core data model changes, save/load design, procedural generation design, rule resolution design | Highest-reasoning model available |
| Long-running autonomous implementation across several files | Strong agentic coding model |
| Normal feature implementation with tests | Default strong coding model |
| Small mechanical edits, formatting, renames, simple JSON content additions | Fast/low-cost model if available |
| Code review, architecture review, bug investigation | High-reasoning or strong review-capable coding model |
| UI polish, text layout, wording cleanup | Standard coding/chat model is acceptable |
| Final decision on design scope, game feel or MVP priorities | Human owner decision required |

### Cross-Model Review

When possible, use a different model family for review than for implementation.

Use cross-model review especially for:

- save/load
- core state mutation
- procedural generation
- event effects
- rule resolution
- faction memory and reputation
- legacy persistence
- Unity scene/prefab architecture that touches core flow

### Escalation Rules

Escalate to a stronger model if:

- the task touches multiple core systems
- the task changes persistent data structures
- the task changes save format
- the task changes the meaning of player knowledge
- the task causes nondeterministic bugs
- tests pass but behavior feels wrong
- the agent is uncertain about architecture
- the task affects the Vertical Slice core loop

### Human Review Required

Human review is required before merging changes that affect:

- design scope
- Vertical Slice priorities
- game feel
- player-facing interpretation mechanics
- save compatibility
- procedural generation rules
- major UI workflow
- faction behavior model
- special location consequences
- Unity scene/prefab structure used by multiple systems

---

## Testing

When changing `Game.Core`, add or update tests.

Prioritize tests for:

- hex coordinates, routes and travel days
- expedition day flow and hunger
- supply consumption and carrying capacity
- scout missions and overdue scouts
- knowledge state updates and knowledge-gated options
- role-gated options and role-triggered scene text
- reputation levels and thresholds
- map notes and markers
- special location state changes
- event resolution
- base phase time advancement
- save/load roundtrip

Do not rely on manual Unity testing for core logic that can be unit-tested.

Unity Play Mode tests may be used for presentation integration later, but Core correctness should not depend on them.

---

## Rebuild Order and Priorities

Follow the order in `docs/bestandsanalyse.md` (section 5). Each step must keep the game runnable and
be testable on its own. The Vertical Slice to reach is defined in `docs/kernkonzept.md` (section 20).

The non-goals in `docs/kernkonzept.md` (section 21) apply: no 4X mechanics, no base economy, no
combat system, no survival or crafting, no multiplayer, mobile, controller or WebGL, no large content
library or final art before the core loop works.

---

## Work Log Requirement

When an agent performs a task, it should record or state:

- model/tool used
- files changed
- tests run
- known risks
- follow-up recommendations

This can be in the PR description, commit message or task summary.
