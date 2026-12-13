# Status – 13.12.2026

Konzept bestätigt. Unity-Projekt real erstellt, lokaler EditMode-Smoke 5/5 bestanden. 81 Pakete TODO, P00-01 DONE, P00-02 VERIFY, P00-03 IN_PROGRESS. G00–G13 offen.

| Feld | Wert |
|---|---|
| Branch / SHA | main (protected); Nachweis-Commit siehe git log |
| Editor / Pipeline | 6000.7.0f1 (ea2b73bb28cf); URP 17.7.0 vorläufig |
| Aktives Paket | P00-03 IN_PROGRESS; P00-02 VERIFY (ADR-011) |
| Nächstes Paket | P00-03 CI vervollständigen; Windows-Nachweise nachholen gemäß ADR-011 |
| Blocker | lokales Python durch MCP gesperrt; vollständige P00-03-Abnahme ausstehend; Linux-Smoke bestanden; Windows-Laufzeitnachweis fehlt (Betreiber hat keinen Windows-Host); einmaliger HID-SIGSEGV beim Editor-Exit (Wiederholung erfolgreich) |
| Letzte Abnahme | P00-01: ecf09cc, GitHub CI 49040198202 und lokaler Status 61426117554 grün; kein G00 |

## Sitzungsjournal
- 12.12.2026 | P00-01 | BLOCKED | 4157ca0, 86e3db3, 354a48a | Editorstart FAIL (HOME) | [Nachweis](docs/P00-01-EVIDENCE.md).
- 12.12.2026 | P00-01 | VERIFY | aktueller Nachweis-Commit siehe git log | EditMode 5/5 PASS, ein Exit-SIGSEGV, Bestätigungslauf erfolgreich; CI NOT RUN | [Nachweis](docs/P00-01-EVIDENCE.md); TestResults/edit-retest.xml | Betreiberfreigabe: CI zuerst, öffentlicher Push erlaubt; unabhängiger CI-Teil P00-03 vorgezogen.

- 12.12.2026 | P00-03 Infrastruktur | BLOCKED | eb639b3 + Nachweis-Folgecommit | Python NOT RUN (Shell-Policy), Push abgelehnt (workflow-Scope), CI NOT RUN | [CI-Nachweis](docs/P00-03-CI.md), Issues #1/#2 | OAuth-Scope klären; P00-02 nicht begonnen.

- 13.12.2026 | P00-03 Infrastruktur | BLOCKED | a3ab870 + Nachweis-Folgecommit | Fresh-clone EditMode 5/5 PASS (a3ab870), Python/Remote-CI NOT RUN, Push workflow-Scope fehlt | [Hybrid-CI](docs/P00-03-CI.md) | P00-02 erst nach P00-01 DONE.

- 13.12.2026 | P00-01 | DONE | ecf09cc | GitHub Validator 0 Fehler, Python 22/22, Unity 5/5 Exit 0 (Fresh Clone), Status 61426117554 | [CI](https://github.com/rygos/camping_empire/actions/runs/49040198202), [Nachweis](docs/P00-01-EVIDENCE.md) | P00-02 als Nächstes.

- 13.12.2026 | P00-02 | VERIFY | Implementierungscommit siehe git log | 23/23 EditMode, 1/1 grafischer PlayMode, zwei vorläufige PC-Builds; native Starttests noch offen | [Nachweis](docs/P00-02-EVIDENCE.md), Issue #3 | Plattformnachweise und exakte Commit-CI ausstehend.

- 13.12.2026 | P00-02 | VERIFY | b83be8e | GitHub CI 49041937625 success, Fresh Clone EditMode 23/23 und PlayMode 1/1, Status 61426678853, beide Development-Builds erfolgreich mit sauberer Commit-Provenienz | [Nachweis](docs/P00-02-EVIDENCE.md) | Linux-Player durch Allowlist blockiert, nativer Windows-Host erforderlich. Beide Laufzeitnachweise NOT RUN; kein G00.

- 13.12.2026 | P00-02 | VERIFY | b83be8e | nativer Linux-Player 1/1 PASS, Exit 0, Commit-Status 61426973945; Windows NOT RUN | [Nachweis](docs/P00-02-EVIDENCE.md) | Betreiberentscheidung zur Verschiebung des Windows-Gates oder Windows-Host erforderlich. P00-03 und G00 nicht abgeschlossen.


- 13.12.2026 | ADR-011 | ACCEPTED | Betreiberfreigabe | Linux primär; Windows-Builds Pflicht, native Windows-Tests deferred/NOT RUN | [ADR](docs/adr/ADR-011-linux-first-windows-runtime-deferral.md) | P00-03 freigegeben, P00-02 bleibt VERIFY.


- 13.12.2026 | P00-03 | IN_PROGRESS | e22f9ec | hosted CI 49043473241 success, 29/29 Python, Fresh Clone EditMode 23/23 / PlayMode 1/1, authenticated statuses 61427238459 / 61427239635 | [CI-Nachweis](docs/P00-03-CI.md) | PR #4 absichtlich fehlgeschlagene Fixture, Run 49043789703 rot wie erwartet. Fixture entfernt. Branchschutz und lokale Automatisierung offen. Windows-Laufzeitnachweise verschoben (ADR-011).


- 13.12.2026 | P00-03 | IN_PROGRESS | PR #4, 87290a9 -> 9dc4dd4 | PR 49043888034 und Push 49043884629 grün, EditMode 23/23 und PlayMode 1/1, Status 61427415551 / 61427416831, main CI 49044258214 grün | Branchschutz aktiv, Merge ohne Bypass. Build-Provenienz-/Log-Validatoren ergänzt; lokale automatisierte E2E-Ausführung noch offen.
