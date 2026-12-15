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

## Prüfergebnisse

Implementierung `d1f1a9085738480ebaf16be11bf0c3e3b9c21b83`,
[PR #87](https://github.com/rygos/camping_empire/pull/87). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 298/298 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61589964345 und 61590041446. XML-SHA-256
`370a7503551ac636aa855bd9ea95395bbeaf6548f83cbefefa046254c224946c` und
`d811ed7636abe7e2d320f00685b14ca37588c660155fe26019be08a21f4e8f12`.
[Push-CI 49435004233](https://github.com/rygos/camping_empire/actions/runs/49435004233)
und [PR-CI 49435012483](https://github.com/rygos/camping_empire/actions/runs/49435012483)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.104s und 0.130s.

Im Arbeitsbaum bestand `WorkOrderTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 298/298 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.098s. Private Berichte:
`TestResults/local-ci/d1f1a9085738480ebaf16be11bf0c3e3b9c21b83/`.
