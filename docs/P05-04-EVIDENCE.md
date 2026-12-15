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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `RepairTests` 2/2 mit Exit 0, danach die Gesamtsuite
EditMode 304/304 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand
52/52 in 0.094s. Berichte: `/tmp/editmode-p05-04-filter.xml`,
`/tmp/editmode-p05-04-full.xml`, `/tmp/playmode-p05-04.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
