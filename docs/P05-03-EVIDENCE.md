# P05-03 – Reinigung und Müll

Issue [#90](https://github.com/rygos/camping_empire/issues/90). Start auf
dem geprüften P05-02-Stand `ba7088e`. [Reinigung](adr/ADR-039-housekeeping.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter HousekeepingTests \
  --output /tmp/editmode-p05-03-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-03-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-03-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-03-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-03.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-03.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-03-cleaning
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-03-cleaning
```

## Abnahme

Schmutz sinkt messbar. Ohne Mittel bleibt der Raum schmutzig. Ein voller
Eimer erzeugt genau einen Auftrag. Eine zweite Reinigung verbraucht nichts
weiter. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen
Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `d065fc37abe74115ce2427704e50a707e13bafb2`,
[PR #91](https://github.com/rygos/camping_empire/pull/91). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 302/302 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61591663350 und 61591733110. XML-SHA-256
`e9284cf682a2c5269dfa47db1a86c22b6bf1fdea08965a3e23c00446381bf36d` und
`a13a47e11627ef53d57e9d1d8f8df35abacc6466092d4f231cdd5fe9a20d2854`.
[Push-CI 49438879296](https://github.com/rygos/camping_empire/actions/runs/49438879296)
und [PR-CI 49438889501](https://github.com/rygos/camping_empire/actions/runs/49438889501)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.131s und 0.096s.

Im Arbeitsbaum bestand `HousekeepingTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 302/302 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.100s. Private Berichte:
`TestResults/local-ci/d065fc37abe74115ce2427704e50a707e13bafb2/`.
