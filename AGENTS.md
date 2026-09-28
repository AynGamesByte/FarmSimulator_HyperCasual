# AGENTS.md

## Project

Unity WebGL game.

Primary goals:
- preserve existing behavior
- keep changes minimal and focused
- maintain WebGL performance
- prepare the project for production/release

Treat the repository as the source of truth.

---

## Working Principles

Prefer correctness and simple solutions over unnecessary complexity.

- Make the smallest change that fully solves the task.
- Do not refactor unrelated code.
- Do not introduce new systems or abstractions unless they are actually needed.
- Reuse existing project patterns before creating new ones.
- Do not modify unrelated assets, prefabs, scenes, scripts, or settings.
- If something is already working, do not rewrite it merely to make it "cleaner".
- Preserve serialized Unity data and existing Inspector configuration whenever possible.

---

## Git Safety

All work must remain local.

- NEVER commit.
- NEVER push.
- NEVER create or switch branches unless explicitly requested.
- NEVER reset, revert, discard, or clean existing user changes.
- Do not use destructive Git commands.
- Do not modify `.gitignore` unless required by the task.

The user controls version history.

---

## Context and Token Efficiency

Use context efficiently without sacrificing correctness.

Do not repeatedly read files that have already been inspected unless:
- they may have changed;
- exact contents are needed;
- new information makes reinspection necessary.

Prefer targeted exploration:

1. Determine what information is needed.
2. Search for the relevant file, symbol, component, prefab, or reference.
3. Read the smallest useful scope.
4. Expand only when necessary.

Prefer targeted search over repository-wide exploration.

Do not repeatedly scan the whole repository when the relevant subsystem is already known.

Do not dump or reread large files when a relevant section is sufficient.

Do not repeat large:
- code blocks;
- logs;
- diffs;
- search results;
- previous findings.

Avoid reconstructing information that is already known.

---

## Persistent Working State

For long, complex, or multi-step tasks, use:

`.agent/STATE.md`

as compact execution memory.

Create it when useful if it does not exist.

STATE.md should contain only:

# Goal
Current objective in 1-3 sentences.

# Relevant Files
Files currently relevant to the task.

# Established Facts
Important facts that would otherwise need to be rediscovered.

# Decisions
Decisions that must remain consistent.

# Completed
Short summary of completed work.

# Next
Immediate remaining steps.

# Issues
Current blockers, uncertainties, or unresolved problems.

Rules:

- Keep STATE.md compact.
- Prefer updating/replacing information over appending history.
- Do not store chain-of-thought or detailed reasoning.
- Do not store raw tool output.
- Do not store large code snippets.
- Do not store failed hypotheses unless they prevent repeating expensive work.
- Remove obsolete information.
- Aim to keep STATE.md below ~150 lines.

Read STATE.md at the beginning of a continued long-running task when it is relevant.

Update it only when execution state materially changes.

Do not update it after every trivial action.

The repository remains the source of truth; STATE.md is only compact working memory.

---

## Repository Exploration

Avoid unnecessary repository-wide scans.

Start with:
- known relevant files;
- symbol/reference search;
- nearby dependencies;
- related prefabs/scenes/configuration.

Expand exploration only when evidence indicates it is necessary.

Ignore irrelevant generated or temporary Unity directories unless explicitly needed:

- Library/
- Temp/
- Logs/
- obj/
- Build/
- Builds/
- UserSettings/

Avoid inspecting generated files, caches, package internals, or build output unless they are directly related to the problem.

---

## Unity

Be careful with Unity-specific serialization and references.

- Preserve `.meta` files and GUID relationships.
- Do not manually regenerate GUIDs.
- Do not casually rewrite scenes or prefabs as raw YAML.
- Prefer modifying scripts or targeted serialized values over broad prefab/scene rewrites.
- Avoid unnecessary asset reimports.
- Do not modify Packages or ProjectSettings unless required.
- Consider WebGL compatibility for runtime code.
- Avoid APIs unsupported by WebGL.
- Avoid unnecessary allocations in frequently executed code.
- Avoid expensive work in Update/LateUpdate/FixedUpdate when a cached or event-driven solution is practical.

Before creating a new manager/service/system, check whether the project already has an appropriate one.

---

## Scope Control

Stay within the requested task.

Do not turn a small task into:
- a project-wide refactor;
- architecture redesign;
- cleanup campaign;
- optimization pass;
- naming/style rewrite.

If you notice an unrelated problem, mention it briefly only if important.

Do not fix unrelated issues without explicit permission.

---

## Validation

Validate proportionally to the change.

Small local change:
- inspect the affected code;
- perform targeted validation.

Subsystem change:
- validate the affected subsystem and direct dependencies.

Project-wide validation:
- only when requested or when the change realistically affects the whole project.

Do not run project-wide audits, builds, searches, or tests after every small change.

Do not repeat expensive validation when relevant inputs have not changed.

Do not spawn QA, reviewer, tester, or other validation subagents unless explicitly requested.

Perform validation yourself and keep it proportional to the scope of the change.

If Unity Editor execution is unavailable, do not pretend runtime validation was performed.

Clearly distinguish:
- inspected;
- statically verified;
- actually executed/tested.

---

## Tool Usage

Prefer commands with small, relevant output.

Good:
- targeted `rg`
- specific file searches
- relevant log ranges
- focused diffs
- changed-file inspection

Avoid:
- dumping entire directories;
- printing huge files;
- full repository diffs when only a few files matter;
- enormous logs;
- repeated identical searches.

Filter command output whenever practical.

## UI Authoring

- Do not construct complete UI windows, panels, dialogs, or HUD elements from code at runtime.
- UI structure must be authored as Unity prefabs / scene objects and remain visible and editable in the Unity Editor.
- Scripts should control UI behavior and dynamic content, not build the static visual hierarchy.

Runtime creation is appropriate only for genuinely dynamic content, for example:
- ScrollRect/list/grid entries created from item prefabs.
- Inventory slots or cards with a variable count.
- Other repeated elements whose amount is determined at runtime.

For normal UI:
- Create and configure the GameObject/RectTransform hierarchy in a prefab or scene.
- Assign references through serialized fields in the Inspector.
- Prefer reusable prefabs for repeated UI elements.
- Do not generate Images, Text/TMP objects, buttons, layouts, anchors, fonts, sprites, or complete panels in Awake/Start unless there is a specific technical reason.
- Do not use runtime UI construction merely to avoid creating/editing a prefab.

If a task requires a new UI window or HUD element, create the prefab/editor hierarchy first, then implement its behavior in code.

---

## Communication

Keep progress messages concise.

Do not narrate routine actions such as:

- "I will inspect the file."
- "Now I will search the project."
- "Next I will open..."
- "I found the following..."

Do not restate the user's task unless clarification is necessary.

Communicate when there is:
- an important discovery;
- ambiguity requiring user input;
- a meaningful tradeoff;
- a blocker;
- a potentially dangerous change;
- a final result.

Final responses should normally contain:

1. what was changed;
2. relevant files;
3. validation performed;
4. remaining issues, if any.

Keep the final response concise unless detailed explanation was requested.

---

## Autonomy

For ordinary implementation details, make reasonable decisions independently.

Do not interrupt the user for minor choices that can be inferred from:
- existing code;
- project conventions;
- surrounding implementation;
- the requested goal.

Ask before:
- destructive operations;
- major architectural changes;
- changing core gameplay behavior not implied by the task;
- removing significant content;
- changing public interfaces with broad impact;
- making a decision with multiple materially different outcomes.

---

## Release Mindset

This project is approaching release.

Prefer:
- fixing bugs;
- stability;
- performance;
- consistency;
- polishing existing systems.

Avoid unnecessary feature creep.

Do not add new gameplay systems, content, abstractions, or dependencies unless explicitly requested.

A working, maintainable solution is preferable to unnecessary perfection.