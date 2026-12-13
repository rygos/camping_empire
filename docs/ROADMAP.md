# Roadmap – Phasen und Gates

Keine Kalendertermine versprochen. Sequenzielle Gates, innerhalb einer Phase Abhängigkeiten aus BACKLOG. Phasen sind Entwicklungsreihenfolge, nicht Umfangskürzung. Aufwand grob S (klein), M (mehrere zusammenhängende Änderungen), L (in Subissues zerlegen); keine Zeitgarantie. Erstes spielbares Produkt G5, erweiterte Beta G11, Release G13. Nicht vorzeitig als fertiges Spiel deklarieren.

| Phase | Ergebnis / Gate | Freigabe-Nachweis |
|---|---|---|
| P00 | G0 Toolchain, Git, CI, Pipeline entschieden | echte Builds, Grafikvergleich, Betreiber-Pipelineentscheidung |
| P01 | G1 deterministischer, speicherbarer Kern | Zeit/Command/RNG/Save/Mod Tests; identische Hashes |
| P02 | G2 Wirtschaft und Reservierung | 8-Platz-Headless-Karriere, Ledger, Buchungsinvarianten |
| P03 | G3 begehbarer Platz und Planen | FPS, Bau/Parzellen, Wegenetz, Kalender/Wetter, sichtbare Zustände |
| P04 | G4 Gäste und Rezeption | echter Gastaufenthalt von Buchung bis Bewertung, Zugangslogik |
| P05 | G5 Vertical Slice: Arbeit und Delegation | mähen/reinigen/reparieren, erster Mitarbeiter, Schicht und Personal, Spieler-Abnahme |
| P06 | G6 Infrastruktur und Bauwirtschaft | belastete Netzwerke, Land, Bauzeit, Wartung/Winter |
| P07 | G7 Personal und Verwaltung vertieft | Abteilungsführung, Einkauf, Buchhaltung/Reports, Insolvenzrettung |
| P08 | G8 Einrichtungen und Handel | Shop/Gastro/Pool/Unterkünfte/Freizeit/Wellness, echter Konsum |
| P09 | G9 Betriebsrealismus | Sicherheit, Dauercamping, Behörden, Versicherung, Marketing, Konzessionen |
| P10 | G10 Skalierung und Content | 1.000 Plätze/3.000 Gäste, fotorealistische Palette und visuelle Abnahme |
| P11 | G11 Spielmodi, Karten, UX, Tuning | Szenarien, Sandbox, Schwierigkeitsprofile, DE/EN, Beta-Gate |
| P12 | G12 Modding und Erweiterbarkeit | Beispielmod, sichere Migration, spätere Koop-Grenze dokumentiert |
| P13 | G13 Release Candidate / 1.0 | vollständige Akzeptanzmatrix, Builds, Lizenzen, manuelle Betreiberfreigabe |

Pro Gate: alle Pflichtpakete der Phase DONE, bestehende Gates regressionsfrei, Nachweis in `docs/gates/Gxx.md` (Vorlage), offene Fehler klassifiziert, manuelle Abnahme explizit dokumentieren. P00/P05/P10/P11/P13 brauchen Betreiber-Spiel-/Sichtprüfung; übrige technische Gates können mit automatisierten Belegen geschlossen werden. Nicht blockierte Folgearbeit nur nach expliziter dokumentierter Ausnahme ohne Gate-Abhängigkeit, Gate bleibt offen. Bei rot gewordener CI Korrektur vor Features. Post-1.0 separat planen: Koop, mehrere Plätze/Kette, erweiterte Karteneditoren, Workshop, dynamische LLM-Dialoge (optional/offline), weitere Länder. Keine Arbeit daran auf Kosten der Kernmechaniken.


ADR-011 (Betreiberfreigabe 13.12.2026): Windows-hostabhängige Nachweise dürfen bei fehlendem Host verschoben werden. Nachfolgearbeit erst bei erfüllten übrigen Kriterien, einschließlich sonstiger Gate- und Betreiberfreigaben. Betroffene Gates bleiben offen; Windows-Builds bleiben Pflicht, kein Release ohne Windows-Abnahme. Siehe [ADR-011](adr/ADR-011-linux-first-windows-runtime-deferral.md).
