# P03-04 – Kalender, Licht und Wetter

Issue [#68](https://github.com/rygos/camping_empire/issues/68). Start auf
dem geprüften P03-03-Stand `2730f75`. [Himmelsvertrag](adr/ADR-028-sky-calendar.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter SkyCalendarTests \
  --output /tmp/editmode-p03-04-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-04-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-04.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-04.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-04.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-04.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-04-calendar
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-04-calendar
```

## Abnahme

Der Jahreswechsel bleibt Winter. Dieselbe Probe wiederholt sich. 08:00 und
18:00 desselben Tages tragen denselben Wetterwurf. Seed 417 hat am 4. Januar
2028 Frost, Wurf 510, und am 15. Januar 2028 klares Wetter, Wurf 7410. Die
Winterpause, die genannten Feiertage und die Wintertage sind vorhanden. Pause
und 10× stehen auf dem Weltbildschirm und nicht im Menü. Das Licht wechselt
zwischen Tag und Nacht, ohne die Simulationsuhr vorzurücken. Das Welt-Save-Schema
bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `SkyCalendarTests` 4/4 mit Exit 0, danach die Gesamtsuite
EditMode 266/266 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.099s. Berichte: `/tmp/editmode-p03-04-filter.xml`,
`/tmp/editmode-p03-04.xml`, `/tmp/playmode-p03-04.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
