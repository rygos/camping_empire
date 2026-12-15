# P05-05 – Arbeitsgeräte und Fahrzeuge

Issue [#94](https://github.com/rygos/camping_empire/issues/94). Start auf
dem geprüften P05-04-Stand `a476634`. [Gerätehof](adr/ADR-041-machine-yard.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter YardTests \
  --output /tmp/editmode-p05-05-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-05-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-05-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-05-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-05.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-05.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-05-yard
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-05-yard
```

## Abnahme

Einsteigen verbraucht Kraftstoff und zählt die Laufzeit. Ein zweiter
Akteur wartet. Überlappung blockiert Fahrt und Rückgabe. Die Rückgabe
bucht nichts. Detailstufe und Save bleiben rund. Das Welt-Save-Schema
bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `0f28f6139b8841bc7473e0e77ab3b488274c6b5a`,
[PR #95](https://github.com/rygos/camping_empire/pull/95). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 306/306 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61593081021 und 61593151533. XML-SHA-256
`d0901bc5db7d58ffc4f1fd4f3b25d9b324564ac03256bb9a645a9b7a7d133168` und
`d5e39e0b38c918bc3a9313c49900cebf00583fc7854ceba48c5406e6b94b6119`.
[Push-CI 49442191233](https://github.com/rygos/camping_empire/actions/runs/49442191233)
und [PR-CI 49442198090](https://github.com/rygos/camping_empire/actions/runs/49442198090)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.106s und 0.144s.

Im Arbeitsbaum bestand `YardTests` 2/2 mit Exit 0. Der Filtername traf
zusätzlich drei bestehende Anreise-Tests, ebenfalls grün. Danach die
Gesamtsuite EditMode 306/306 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.097s. Private Berichte:
`TestResults/local-ci/0f28f6139b8841bc7473e0e77ab3b488274c6b5a/`.
