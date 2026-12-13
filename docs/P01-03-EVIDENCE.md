# P01-03 – Entity Registry und Content

Issue [#42](https://github.com/rygos/camping_empire/issues/42). Entwicklung auf
dem geprüften P01-02-Stand `9aaf8bd`. [Katalog- und ID-Vertrag](adr/ADR-015-content-catalog.md)

## Akzeptanz und betroffene Dateien

- `EntityRegistry.cs` verwendet die bereits vorhandene `EntityIdSequence`.
  Die Tests prüfen Wiederaufbau mit Einfügelücken, stabile numerische
  Reihenfolge, Ablehnung doppelter und außerhalb des gespeicherten Bereichs
  liegender IDs sowie fehlender Definitionen. Eine kurze Probe misst
  10.000 Registry-Lookups ohne zeitliche Bestehensgrenze.
- `ContentDefinition.cs` und `ContentCatalog.cs` prüfen IDs, Versionen,
  Referenzen und Duplikate. Die EditMode-Fixture prüft den unabhängig
  berechneten SHA-256-Hash des eingecheckten `ReferenceCatalog.json` und
  liest zusätzlich dieselben Daten in abweichender Reihenfolge ein.
- `ContentCatalogJson.cs` prüft die Eingabeform v1. Negative Tests decken
  fehlerhaftes JSON, falsche Typen und unbekannte oder wiederholte Felder ab.
  `ContentCatalogAsset.cs` übernimmt die Unity-Authoring-Felder in den
  gemeinsamen Katalog. Der EditMode-Test erstellt und speichert ein
  temporäres Unity-Asset, prüft den gleichen Hash und vergleicht gespeicherte
  Bytes, serialisierte Felder und den Dirty-Status vor und nach dem Import.

## Prüfablauf

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p01-03-entity-content
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p01-03-entity-content
```

Zwei getrennte EditMode-Editorprozesse prüfen den gleichen Referenzhash.
PlayMode deckt den bisherigen Offline-Menüfluss ab. Native Builds,
Plattform-Smokes und Sichtabnahme für P01-03 sind NOT RUN. Der Adapter nutzt
ein ScriptableObject für Daten ohne Änderung an Plattformcode, Szenen oder UI.
