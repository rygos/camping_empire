# P00-01 – Toolchain evidence (2026-12-12)

Status: BLOCKED. Local Git baseline ba0110a, main, initially clean.
Remote origin configured; git ls-remote --heads origin and --symref origin HEAD returned no refs. gh repo view / issue list / auth status failed because CLI is unauthenticated. No remote CI or issue claimed.

Unity official release 6000.7.0f1 dated 2026-12-09; see SOURCES.md. Host Garuda Linux, Git 2.56.1, GCC 16.2.1, Clang/CMake/Ninja/Vulkan tools/Wine/PowerShell/.NET on PATH. dotnet execution not allowed by shell connector. Git LFS, Blender and MinGW cross compiler not found on PATH. Disk free 172G.
Unity Hub installed; ~/.local/bin/unity is a separate executable (not verified as editor). Default ~/Unity/Hub/Editor and ~/Unity absent. Bounded home search did not locate an Editor; broader search timed out. Entitlement license file exists; contents not read, activation not verified. Windows host/editor and build modules not verified.

## Local issue P00-01
Acceptance plan: check ignore and attributes, create project using real pinned editor, import without compile errors, commit generated ProjectVersion/manifest/lock and metadata, execute EditMode smoke with XML/log and count, confirm Linux smoke or supported fallback, verify Windows/Linux build module availability and license, review secrets, confirm remote CI when available.
Independent work: root Git ignore and attributes rules; no guessed package versions or fabricated Unity project. LFS configuration deferred pending installation and quota. Unity Force Text and visible metadata require actual editor settings verification.

## Required next steps
Install or locate 6000.7.0f1 via Hub, include Windows and Linux build support, verify existing entitlement through editor, provide connector permission for the editor executable and its batch arguments. On Garuda failure use supported Ubuntu/Windows fallback. Authenticate GitHub or provide appropriate connected access; verify runner and repository policies before remote CI. No purchases or license changes.
Unity import, smoke, platform module checks and remote CI: NOT RUN.

## Follow-up – 2026-12-12
Operator installed Unity; CLI 1.0.0-beta.5 registered existing editor with `unity editors add /home/ryg/Unity/Hub/Editor/6000.7.0f1/Editor/Unity`. Structural verification passed (editor, documentation, WebGL); Linux standalone directory exists. Module listing confirms linux-il2cpp and windows-mono not installed. CLI license status active Unity Personal (Assigned). Real editor process reports 6000.7.0f1 (ea2b73bb28cf), resolves Personal entitlement, exits 1 because HOME is unset. Initial protocol mismatch recovered automatically. No license contents or raw logs committed.
Attempted `unity projects new Bootstrap --path <repo>/Temp --editor-version 6000.7.0f1 --template com.unity.template.urp-blank --non-interactive`; fails before import. Existing root was rejected by CLI, so temporary staging path inside repository used. URP blank 17.3.2 installed template is provisional per ADR-002, not final pipeline selection. ProjectVersion/package lock and EditMode: NOT RUN/not generated.
Git author/committer identity now resolves. gh auth status still reports not logged in; remote refs absent. Explicit env HOME assignment rejected by connector policy; operator must configure HOME=/home/ryg in connector environment (preferred), or allow narrowly scoped env invocation for unity/gh. Do not bypass policy. Windows and Linux IL2CPP modules need installation, no experimental backend selected.
Repository tests: 84/84 IDs/status tuples match Markdown/CSV/JSON; 5/5 ignore paths, 3/3 text/eol attributes and PNG binary attribute matched. CSV retains original CRLF; explicitly recognizes CR at EOL without disabling other whitespace checks.
