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

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `GuestBookTests` 5/5 mit Exit 0, danach die Gesamtsuite
EditMode 283/283 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.097s. Berichte: `/tmp/editmode-p04-01-filter.xml`,
`/tmp/editmode-p04-01.xml`, `/tmp/playmode-p04-01.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
