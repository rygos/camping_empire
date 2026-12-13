# ADR-011 – Linux-first development and deferred native Windows verification

Status: Accepted by Marcel, 13.12.2026.
Supersedes only the scheduling of native Windows runtime verification in ADR-004 and the default dependency/gate order. Hybrid CI remains in effect.

## Context
P00-02 implementation b83be8edfd4129110a62924b5cc31e4601e06175: hosted CI 49041937625 successful, EditMode 23/23, graphical PlayMode 1/1, clean-source Linux and Windows x64 development builds successful, native Linux smoke exit 0 (status 61426973945). No native Windows host is currently available. Wine is not a native Windows acceptance environment.

## Decision
- Garuda Linux is the primary development and execution environment. Both Windows and Linux x86-64 remain mandatory target platforms.
- Continue cross-building Windows at every platform-affecting package and phase gate; build success is not a runtime test. Keep exact commit, provenance and logs.
- Defer only native Windows runtime/smoke, Windows-specific visual/performance and other Windows-host-dependent verification while unavailable. Mark each affected criterion NOT RUN / deferred under ADR-011, track the outstanding proof on its original issue and in STATUS. Never mark such a criterion passed.
- A downstream package may start when all non-deferred prerequisites and non-deferred gate criteria have passed, with the remaining Windows-only debt recorded explicitly. Packages and gates with deferred required evidence remain VERIFY/BLOCKED, not DONE or passed. This is a dependency permission, not an acceptance waiver.
- No exception for failed Linux, repository, simulation, build, security, license or other non-Windows criteria; no skipping the pipeline decision or other human gate approvals.
- When a native Windows environment is available, prioritize the accumulated verification matrix, run current builds and necessary historical regression fixtures, record failures and remedy them before closing affected issues/gates. No release without complete native Windows and Linux acceptance.

## Consequences
P00-02 may unblock P00-03 under this narrow exception because all its non-deferred technical prerequisites are evidenced; P00-02 remains VERIFY (#3). P00-03 and later work remain subject to all their other prerequisites. No additional purchases, runner registration or distribution permission. Revisit at every phase gate and when a Windows host becomes available.
