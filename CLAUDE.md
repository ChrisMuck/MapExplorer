# CLAUDE.md

This project uses `AGENTS.md` as the main repository instruction file.

Before making changes, read:

- `AGENTS.md`
- `docs/kernkonzept.md` — the single source of truth for the game concept, presentation, architecture and scope
- `docs/bestandsanalyse.md` before changing existing systems — what is kept, what is rebuilt, and in which order

`docs/beispielkette_halven.md` is the first mystery written out as content. Documents under
`docs/archiv/` are superseded; use them only to look up details of existing code or data formats, and
follow `docs/kernkonzept.md` wherever they disagree.

---

## Claude Code Model Guidance

Prefer model aliases over pinned model names.

Suggested usage:

- `sonnet`: daily coding tasks and normal feature implementation
- `opus`: complex reasoning, architecture, difficult debugging and major reviews
- `opusplan`: complex tasks where planning should use a stronger model before execution
- `haiku`: simple mechanical edits only
- `fable` or `best`: hardest, longest-running tasks when available and justified

Do not use a fast/simple model for:

- save/load
- core data model changes
- `WorldState` / `KnowledgeState` / `PlayerNotes` separation
- event/risk resolution
- procedural generation design
- major refactors
- Vertical Slice core loop changes
- Unity scene/prefab architecture that affects multiple systems

---

## Most Important Project Rules

- The project uses **Unity 6.5 + C#**.
- Do not place game rules inside Unity scenes, prefabs, GameObjects, MonoBehaviours or UI scripts.
- Preserve the separation between `WorldState`, `KnowledgeState` and `PlayerNotes`.
- Keep the project focused on the Vertical Slice.
- Use commands for player actions.
- Add or update tests when changing `Game.Core`.
- Map: hidden logical hex grid, low-poly 3D presentation with a freely rotatable orthographic camera, relief only visual, no permanent visible hex lines.
- No failure through bad luck: the expedition's outcomes follow rules and decisions, never dice, including travel. Only scouts sent ahead meet seeded chance, and only when a danger lies on their route; experience (stars 0 to 5) and behaviour weigh it. Hazards are foreseeable world state with certain consequences. Randomness never decides the expedition's progress; the world may develop with seeded randomness (weather, territory, changing places), but never without a prior warning.
- A missing role hides an option entirely; roles reveal opportunities through scene text.
- Use portraits/images/placeholders for important communication and discoveries.
- Change the concept only in `docs/kernkonzept.md`.
- Ask for human review before major scope, architecture, save-format, scene/prefab or UI workflow changes.
