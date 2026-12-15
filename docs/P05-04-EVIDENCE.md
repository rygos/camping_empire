# P05-04 – Reparatur und Werkzeuge

Issue [#92](https://github.com/rygos/camping_empire/issues/92). Start auf
dem geprüften P05-03-Stand `26a8e00`. [Reparatur](adr/ADR-040-site-repair.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter RepairTests \
  --output /tmp/editmode-p05-04-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-04-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-04-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-04-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-04.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-04.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-04-repair
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-04-repair
```

## Abnahme

Der Defekt ist sichtbar. Die Reparatur verbraucht ein Teil und 20
Spielminuten. Das falsche Werkzeug blockiert. Auf Distanz ohne Auftrag
bleibt der Defekt. Eine zweite Reparatur verbraucht nichts weiter. Das
Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und
keinen Schlaf.

## Prüfergebnisse

Implementierung `f495fcd556ae7686532d48df99d49aa8fb1c8700`,
[PR #93](https://github.com/rygos/camping_empire/pull/93). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 304/304 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61592425086 und 61592491929. XML-SHA-256
`3dc712db77ad9b3f24cec4f43f1324c66ca8bb66a936ff994903e5172e446e10` und
`a8062ae3041e7e01e27bef8b26900591cce3071bf8daffe4ae628103b109ea59`.
[Push-CI 49440631849](https://github.com/rygos/camping_empire/actions/runs/49440631849)
und [PR-CI 49440639074](https://github.com/rygos/camping_empire/actions/runs/49440639074)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.110s und 0.090s.

Im Arbeitsbaum bestand `RepairTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 304/304 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.094s. Private Berichte:
`TestResults/local-ci/f495fcd556ae7686532d48df99d49aa8fb1c8700/`.
