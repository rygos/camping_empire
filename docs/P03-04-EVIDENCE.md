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

## Prüfergebnisse

Implementierung `bbeb32cc7d2fa9263e71484553c6fe2bbce3adda`,
[PR #69](https://github.com/rygos/camping_empire/pull/69). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 266/266 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61575346671 und 61575463230. XML-SHA-256
`cc19fd6a54663a6b78cb145735e8ce022e798dde0a6b3e0cff7de3d7faeea293` und
`002c7e56a26a8be91c404d68f79b41afb3340f71ea9f4ddb89c37b923279d1ce`.
[Push-CI 49403803156](https://github.com/rygos/camping_empire/actions/runs/49403803156)
und [PR-CI 49403828764](https://github.com/rygos/camping_empire/actions/runs/49403828764)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.192s und 0.105s.

Im Arbeitsbaum bestand `SkyCalendarTests` 4/4 mit Exit 0, danach die
Gesamtsuite EditMode 266/266 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.099s. Private Berichte:
`TestResults/local-ci/bbeb32cc7d2fa9263e71484553c6fe2bbce3adda/`.
