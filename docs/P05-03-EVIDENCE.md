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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `HousekeepingTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 302/302 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.100s. Berichte: `/tmp/editmode-p05-03-filter.xml`,
`/tmp/editmode-p05-03-full.xml`, `/tmp/playmode-p05-03.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
