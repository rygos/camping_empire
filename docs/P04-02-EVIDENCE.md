# P04-02 – Gäste-Navigation und Tagesplan

Issue [#76](https://github.com/rygos/camping_empire/issues/76). Start auf
dem geprüften P04-01-Stand `90c708b`. [Tagesplan](adr/ADR-032-guest-day.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter GuestDayTests \
  --output /tmp/editmode-p04-02-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-02-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-02.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-02.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-02.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-02-dayplan
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-02-dayplan
```

## Abnahme

Ein Gast geht zur Dusche und danach zur Ruhe. Ist der nähere Sanitär voll,
wartet er dort. Ein Defekt fällt aus der Wahl, der nächste offene Sanitär
ist die Alternative. Vor der Ankunft gibt es keinen Weg, keine Dusche und
keine Ruhe. Die Dusche ist freier Zugang und bucht nicht. Das Welt-Save-Schema
bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `GuestDayTests` 4/4 mit Exit 0, danach die Gesamtsuite
EditMode 287/287 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.111s. Berichte: `/tmp/editmode-p04-02-filter.xml`,
`/tmp/editmode-p04-02.xml`, `/tmp/playmode-p04-02.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
