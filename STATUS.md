# Status – 12.12.2026

Konzept bestätigt. Unity-Projekt real erstellt, lokaler EditMode-Smoke 5/5 bestanden. 83 Pakete TODO, P00-01 VERIFY. G00–G13 offen.

| Feld | Wert |
|---|---|
| Branch / SHA | main; Nachweis-Commit siehe git log |
| Editor / Pipeline | 6000.7.0f1 (ea2b73bb28cf); URP 17.7.0 vorläufig |
| Aktives Paket | P00-01 VERIFY |
| Nächstes Paket | P00-02 nach zulässiger Freigabe |
| Blocker | Remote öffentlich, keine Push-/Veröffentlichungsfreigabe; kein self-hosted Runner; CI noch nicht eingerichtet; grafische Sitzungsvariablen fehlen; einmaliger HID-SIGSEGV beim Editor-Exit (Wiederholung erfolgreich) |
| Letzte Abnahme | Konzeptfreigabe; lokaler Garuda-EditMode-Smoke bestanden, keine Gate-Abnahme |

## Sitzungsjournal
- 12.12.2026 | P00-01 | BLOCKED | 4157ca0, 86e3db3, 354a48a | Editorstart FAIL (HOME) | [Nachweis](docs/P00-01-EVIDENCE.md).
- 12.12.2026 | P00-01 | VERIFY | aktueller Nachweis-Commit siehe git log | EditMode 5/5 PASS, ein Exit-SIGSEGV, Bestätigungslauf erfolgreich; CI NOT RUN | [Nachweis](docs/P00-01-EVIDENCE.md); TestResults/edit-retest.xml | Betreiberfreigabe zur Lösung der CI-Abhängigkeit, danach P00-02. Keine abhängigen Pakete vorgezogen.
