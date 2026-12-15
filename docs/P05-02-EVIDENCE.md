# P05-02 – Mähen und Heckenpflege

Issue [#88](https://github.com/rygos/camping_empire/issues/88). Start auf
dem geprüften P05-01-Stand `d4f8a99`. [Pflege](adr/ADR-038-ground-care.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter GroundCareTests \
  --output /tmp/editmode-p05-02-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-02-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-02-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-02-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-02.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-02-grounds
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-02-grounds
```

## Abnahme

Die gemähte Fläche ist sichtbar kürzer. Zeit und Verbrauch folgen der Fläche.
Nur die bearbeitete Fläche ändert die Höhe. Spieler und Mitarbeiter erzielen
dieselbe Endhöhe. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen
Hunger, keinen Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `a87b9b2d90a19f1346e868488954f61630c2106d`,
[PR #89](https://github.com/rygos/camping_empire/pull/89). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 300/300 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61590864592 und 61590930575. XML-SHA-256
`5eb9a616203f2fcca40ce9e6b38d2ffb761724d9c10ac268a5400ae2ea9deedc` und
`b0d8b15a31a6f0e9241ca44310c44edbae4a5a4fff3ebcfd8c6ef5592f6ef951`.
[Push-CI 49436888480](https://github.com/rygos/camping_empire/actions/runs/49436888480)
und [PR-CI 49436896058](https://github.com/rygos/camping_empire/actions/runs/49436896058)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.180s und 0.104s.

Im Arbeitsbaum bestand `GroundCareTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 300/300 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.096s. Private Berichte:
`TestResults/local-ci/a87b9b2d90a19f1346e868488954f61630c2106d/`.
