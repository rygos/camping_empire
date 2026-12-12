# Technische Architektur

## Toolchain und Repository
Unity 6.7 LTS vorgeschlagen; genauer Patch, Paketversionen, Lizenz und Build-Support in P00-01 verifizieren. C# mit von Unity unterstütztem Sprach-/API-Level, reine Core-Assembly auf kompatiblem Target, kein ungeprüftes neuestes .NET API. URP/HDRP Spike P00-04; danach ein Pipelineprofil, kein dualer Content-Zwang. Pakete: Input System, UI Toolkit (Runtime), AI Navigation, Localization, Addressables bei Bedarf, Test Framework, optional Burst/Jobs nach Profiling. Keine Paketversion raten; `Packages/manifest.json`, `packages-lock.json`, `ProjectSettings/ProjectVersion.txt` committen. Blender für 3D; FBX/glTF über verifizierte Importer. Windows/Linux x86-64, Vulkan/DX11/DX12 nach Test. Lokales Garuda KDE nur nach Smoke; unterstützte Linux-/Windows-Umgebung als Fallback. Git LFS für große Binärassets (Quote vorab klären), sichtbare Meta-Dateien, Force Text, ignoriert Library/Temp/Logs/Builds/Secrets. Keine Bibliothek- oder Cache-Commits.

```text
Assets/CampingEmpire/
  Core/             # pure C# .asmdef, noEngineReferences
  Application/      # commands, queries, DTOs, use cases
  Infrastructure/   # save, filesystem, content loaders, diagnostics
  UnityAdapters/    # world presentation, input, physics, nav, audio
  UI/               # UXML, USS, view models, localization
  Content/          # data, ScriptableObject authoring, prefabs
  Scenes/           # Bootstrap, MainMenu, World, additive chunks
  Editor/           # validators, generation tools, build runners
  Tests/EditMode/   # core + editor tests
  Tests/PlayMode/   # integration and UI
Packages/ ProjectSettings/ docs/ tools/ .github/workflows/
```

Dependencies: Core → none; Application → Core; Infrastructure → Core/Application; UnityAdapters/UI → Application (+ read-only Core types); Composition root wires interfaces. Core not reference MonoBehaviour, Transform, NavMesh or UnityEngine. ScriptableObjects author definitions only; validated immutable DTOs load into Core. No mutable state in SO assets. Presentation objects can disappear without deleting business entities. Unit tests use in-memory ports. Optional standalone headless runner shares exact Core sources/assembly with Unity; avoid two implementations. If SDK target mismatch, use Unity EditMode batch as baseline and resolve through ADR.

## Authority and commands
`SimulationHost` owns `WorldState`, `SimClock`, `CommandQueue`, `EventJournal`, deterministic RNG streams and indexes. All player actions, workers and mods submit typed command DTOs with command ID, actor ID, target ID, expected version (where needed) and parameters. Validation checks permission, bounds, resource ownership, availability, funds and state preconditions, then commits all mutations or none. Return Result with stable error code and localized UI key. Events only after commit; subscribers cannot recursively mutate authority. Queries read immutable snapshots / paged projections. Systems communicate by explicit contracts; avoid per-frame full scans and event storms.

Example: `CompleteWork(taskId, actorId, expectedRevision)` verifies claim and remaining progress, consumes reserved resources, updates condition, records expense exactly once, releases task and emits `WorkCompleted`. If player and worker race, stable command ordering and version check reject second completion. UI shows reason, updates from snapshot. Same approach for booking, purchases, cash and construction.

## Time model and determinism
Integer game minute since scenario epoch; 1x proposed 1 minute per real second. Real frame delta only in host accumulator, never core. Pause processes allowed management commands without ticking, physical tasks blocked. Commands ordered by (tick, monotonic sequence); stable entity IDs/iteration sorting, explicit seeded streams per subsystem, stable tie-breaking. Tick phases: scheduled boundary events/weather; queued commands; arrivals/departures; demand/guest intents; task generation/dispatch; work/consumption/utility allocation; commerce/ledger; conditions/reputation; periodic summaries. Define explicit sub-order for midnight: previous-day usage close, bills/payroll due, new date/rates, arrivals. No frame-based random. Every command uses a transaction or validated delta. 1/2/5/10x use same minute updates, fixed work budget per frame and visible lag/auto throttle, never drop minutes. Winter-skip uses same event boundaries (batch only proven equivalent), stops on critical issues. Deterministic state hash uses sorted canonical data, excludes visual transforms, timestamps of logging, cache. Cross-platform integer/fixed precision simulation where meaningful; float geometry quantized at authoring boundary. No claim of deterministic Unity physics.

## World representation and AI tiers
Chunks + grid/spatial index, quantized positions (cm), polygons for plots and zones, graphs for pedestrian, vehicle and utility networks. NavMesh per chunk / incremental bake after building; path graph serves abstract simulation. Logical positions/route progress authoritative; near agents have presentation NavMesh follower and animation; route failure becomes structured error and replan, not teleport to completion. Interaction point reservations for toilets, tables, jobs, vehicles. Hysteresis for near/far transitions, pooled visuals, no duplicate person entity, no loss of reservations or progress. Far guests simulated as individuals with scheduled next event, rendering omitted. High speed: visually blend to logical state, no physics-based business accounting. Traffic: route segments, queues, conflict points, parking; physical player vehicle control separated from logical travel. Burst/Jobs/ECS only for measured bottlenecks, never mandatory rewrite. Stream scene chunks, occlusion, LODs, instancing, budgets in TESTING.

## Persistence and data mods
Local versioned snapshot + optional bounded command journal. Header magic/schema/content version, build version, clock, seed, required mods, checksum. Canonical serialization, explicit DTOs (no polymorphic arbitrary type activation). Snapshot at tick boundary, write temp same volume, flush, validate, rotate previous-good backup and atomic replace where platform permits; recover newest valid generation, never silently delete old save. Manual slots, autosave, pause/load UI, future schema rejection, migrations sequential and tested on immutable fixtures. Stable IDs independent of scene GUID and content names. Unknown optional definition falls back only with explicit mapping and warning; required missing mod blocks load without overwriting. No dependence on absolute local paths. Save size target 100 MB at large resort, tune after measurements.

Content registry namespace `base:...` or `modid:...`, versioned JSON schemas for catalog/rules/locales/scenarios; mod manifests with dependencies/version/license, deterministic ordering, validation and conflict reporting. No DLL/script loading, no network by default; assets import only through explicit future approved pipeline. Preserve future Koop: actor identity, commands/queries, authority boundary, deterministic IDs, snapshot/delta interfaces. Singleplayer no networking stack required; later host authoritative, no promise of lockstep physics. Multiplayer cannot delay 1.0.

## UI and input
UI Toolkit windows over first-person or planner, shared read models, command dispatch, focus stack. Input maps Gameplay/Vehicle/Planner/UI with explicit priority, release capture on close, no click-through. Independent physics time and simulation time; pause policy consistent. Camera modes share target selection and stable object ID. Localized text and accessibility, rebind, game speed controls. All financial views read same ledger, not recalculate business logic.

## Failure and observability
Structured category logs, correlation/command IDs, no PII, bounded files. Metrics for tick duration, queue depth, agent count/tiers, path retries, allocation, frame, memory; dev diagnostics only. Error handling: rejected commands show reason, failed path retry with bounded backoff, failed save keeps good generation, missing content error before mutation. Core invariant failure stops tick and preserves last good save; do not silently ignore. Separate dev seed scenarios and production build. Architecture decisions recorded before major change.
