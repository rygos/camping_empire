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

## Prüfergebnisse

Implementierung `906c10b87d096680769348b46c7ce10d9a943dcc`,
[PR #77](https://github.com/rygos/camping_empire/pull/77). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 287/287 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61583120387 und 61583219874. XML-SHA-256
`09d8645eea3c52c154878afa0082a25349f94e1f70ea98a34664aa977bfa79c9` und
`b19a9afd36731d46dbe39a766eead1354e3ffa5ad43495967607282226bf805a`.
[Push-CI 49420001965](https://github.com/rygos/camping_empire/actions/runs/49420001965)
und [PR-CI 49420009424](https://github.com/rygos/camping_empire/actions/runs/49420009424)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.135s und 0.124s.

Im Arbeitsbaum bestand `GuestDayTests` 4/4 mit Exit 0, danach die
Gesamtsuite EditMode 287/287 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.111s. Private Berichte:
`TestResults/local-ci/906c10b87d096680769348b46c7ce10d9a943dcc/`.
