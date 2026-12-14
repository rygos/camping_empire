# P04-01 – Gästeprofile und Lebenszyklus

Issue [#74](https://github.com/rygos/camping_empire/issues/74). Start auf
dem geprüften P03-06-Stand `3494efd`. [Gästevertrag](adr/ADR-031-guest-lifecycle.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter GuestBookTests \
  --output /tmp/editmode-p04-01-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p04-01-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p04-01.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p04-01.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p04-01.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p04-01.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p04-01-guests
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p04-01-guests
```

## Abnahme

Familie, Naturcamper, Mobilitätsbedarf und Hund passen nur zu passenden
Angeboten. Ein Preis über dem Restbudget bucht nicht. Identitäten sind
einmalig. Checkout ist einmalig und schreibt die Erinnerung an diesen
Aufenthalt. Die Haushaltskasse ist kein Hauptbuch. Das Welt-Save-Schema
bleibt 2. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

## Prüfergebnisse

Implementierung `66d0e47c6061c22cb3dc867b763f04f8bbb23263`,
[PR #75](https://github.com/rygos/camping_empire/pull/75). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 283/283 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61581352742 und 61581480835. XML-SHA-256
`041724af146b1875fbdf58d94464ca8576eb04df9243ea1578ea2263310ba976` und
`6ea3b41151e9861714b4aa79dcfb73c9475c72e07f04f26b2e215f6eb22325c6`.
[Push-CI 49416204884](https://github.com/rygos/camping_empire/actions/runs/49416204884)
und [PR-CI 49416211520](https://github.com/rygos/camping_empire/actions/runs/49416211520)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52
in 0.104s und 0.103s.

Im Arbeitsbaum bestand `GuestBookTests` 5/5 mit Exit 0, danach die
Gesamtsuite EditMode 283/283 und PlayMode 1/1 jeweils mit Exit 0. Python
bestand 52/52 in 0.097s. Private Berichte:
`TestResults/local-ci/66d0e47c6061c22cb3dc867b763f04f8bbb23263/`.
