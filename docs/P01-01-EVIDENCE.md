# P01-01 – SimClock und RNG

Issue [#38](https://github.com/rygos/camping_empire/issues/38). Beginn nach
Betreiberfreigabe in [ADR-012](adr/ADR-012-urp-selection.md). Zeit- und
Replay-Vertrag in [ADR-013](adr/ADR-013-simulation-time-and-random-state.md).

## Umsetzung und Akzeptanz

- `SimClock.cs` speichert ganze Szenariominuten und berechnet die virtuelle
  Kalenderzeit. Schaltjahre, Monats- und Jahreswechsel sowie der normale
  und der erschöpfte Kalenderbereich werden in EditMode geprüft.
- `SimulationClockDriver.cs` nimmt Zeitdeltas an der Anwendungsgrenze an.
  Die Tests prüfen Pause, Tempowechsel, Bruchteile und das minutenweise
  Abarbeiten eines Rückstands über mehrere Aufrufe.
- `SimulationRandom.cs` kapselt Replay und getrennte Subsystemzustände.
  Ein Referenzvektor prüft die Ausgabefolge. Weitere Fälle prüfen
  Zustandswiederherstellung, Stream-Trennung und beschränkte Ziehungen.
- `EntityIdSequence.cs` liefert stabile fortsetzbare Zahlen-IDs und
  erkennt Überlauf. Die 30-Tage-EditMode-Fixture verarbeitet Entitäten in
  aufsteigender ID-Reihenfolge und vergleicht den SHA-256-Zustand bei
  1×, 2×, 5× und 10× bei abweichender Einfügefolge.

Die Unity-Spielszene erhält ihre Zeit erst über den folgenden Simulationshost.
Das Paket enthält weder neue Bedienoberfläche noch Änderungen am Save-Format.

## Prüfablauf

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-01-clock-rng
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-01-clock-rng
```
