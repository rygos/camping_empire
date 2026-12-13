# P01-02 – Commands und Transaktionen

Issue [#40](https://github.com/rygos/camping_empire/issues/40). Entwicklung auf
dem geprüften P01-01-Stand `c7115c4`. [Command-Vertrag und Reihenfolge](adr/ADR-014-command-transactions.md)

## Akzeptanz und betroffene Dateien

- `CommandQueue.cs` verarbeitet fällige Commands stabil nach Minute und
  Einreichungsfolge. Der Test reicht unterschiedliche Minuten und IDs in
  abweichender Reihenfolge ein und prüft, dass Zukunftsarbeit wartet.
- `SimulationCommand.cs` definiert typisierte Requests, Ergebnisse und
  Fehlercodes. Der Host weist doppelte IDs vor und nach Ausführung ab.
  Die Versionsprüfung erfolgt pro Command vor der Anwendung.
- `SimulationHost.cs` und `ResourceStock.cs` prüfen Bestand, Kapazität,
  Eigentümer und Typ. Im Rollback-Test gelingt die erste Buchung in der
  Vorbereitung und die zweite wird absichtlich wegen Zielkapazität
  abgewiesen. Ein anschließender Command beweist mit realer Bestandsprüfung,
  dass nichts aus dem fehlgeschlagenen Transfer übernommen wurde.
- `WorldSnapshot.cs` stellt unabhängige Bestandsansichten und Ereignisdaten
  bereit. Mehrere erfolgreiche Transferschritte teilen dieselbe Revision.
  Der Test mutiert die ursprüngliche Eingabeliste und prüft alte Snapshots
  nach dem Commit. Eine kurze EditMode-Probe verarbeitet 10.000 Commands
  und prüft Bestand, Revision und Journalgröße. Die Zeitmessung hat keine
  Bestehensgrenze und dient als Basiswert für den neuen Core-Pfad.

## Prüfablauf

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-02-command-transactions
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-02-command-transactions
```

Der Simulationshost ist in diesem Paket über reine C#-Aufrufe und EditMode
ausführbar. Die Unity-Welt und ein persistenter Spielstand kommen in den
dafür vorgesehenen Folgepaketen hinzu. Die bestehende PlayMode-Suite prüft
den Offline-Menüfluss auf Regressionen.
