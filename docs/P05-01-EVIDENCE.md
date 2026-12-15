# P05-01 – WorkOrder-Kern

Issue [#86](https://github.com/rygos/camping_empire/issues/86). Start auf
dem geprüften P04-06-Stand `cbba10a`. [WorkOrder](adr/ADR-037-work-order.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter WorkOrderTests \
  --output /tmp/editmode-p05-01-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p05-01-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p05-01-full.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p05-01-full.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p05-01.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p05-01.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p05-01-work
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p05-01-work
```

## Abnahme

Spieler und NPC liefern im Rennen genau einen Claim. Pause und Save mitten in
der Arbeit behalten den Fortschritt. Abgeben behält den Rest. Die
Fertigstellung schreibt die Ausgabe genau einmal. Das Welt-Save-Schema bleibt
2. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `WorkOrderTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 298/298 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.098s. Berichte: `/tmp/editmode-p05-01-filter.xml`,
`/tmp/editmode-p05-01-full.xml`, `/tmp/playmode-p05-01.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
