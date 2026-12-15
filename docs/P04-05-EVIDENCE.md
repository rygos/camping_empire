# P04-05 – Zugang und Gästeverwaltung

Issue [#82](https://github.com/rygos/camping_empire/issues/82). Start auf
dem geprüften P04-04-Stand `948631d`. [Zugang](adr/ADR-035-access-gate.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter AccessGateTests \
  --output /tmp/editmode-p04-05-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-05-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-05.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-05.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-05.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-05.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-05-access
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-05-access
```

## Abnahme

Ein Tagesgast kommt nur in die gebuchte Zone. Die Sanitärzone ist um 400
geschlossen und um 480 offen. Das Schwimmbad bleibt für diese Karte zu. Um
580 ist die Karte abgelaufen. Checkout widerruft auch bei geschlossener Zone,
und der Einlass nennt danach den Widerruf. Der Haushaltsbeutel bleibt bei
null. Die Abmeldung an der Zone ruft nicht die Gastabreise auf. Das
Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und
keinen Schlaf.

## Prüfergebnisse

Implementierung `dc2bd22c051934300c15cbe3d4d76007cfd3f3bf`,
[PR #83](https://github.com/rygos/camping_empire/pull/83). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 294/294 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61586281300 und 61586365693. XML-SHA-256
`6e61baad936f85c1e3296d7f2bf09ef6505980ea74fd9f54b94b6d2ad8a20e2e` und
`574c810e19d79c00026d7b492ef2f60b6b5e411438237f95687d9e0b56883956`.
[Push-CI 49426857161](https://github.com/rygos/camping_empire/actions/runs/49426857161)
und [PR-CI 49426864401](https://github.com/rygos/camping_empire/actions/runs/49426864401)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.099s und 0.108s.

Im Arbeitsbaum bestand `AccessGateTests` 2/2 mit Exit 0, danach die
Gesamtsuite EditMode 294/294 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.097s. Private Berichte:
`TestResults/local-ci/dc2bd22c051934300c15cbe3d4d76007cfd3f3bf/`.
