# P03-06 – Weltzustände und Gebäude-Basis

Issue [#72](https://github.com/rygos/camping_empire/issues/72). Start auf
dem geprüften P03-05-Stand `72f439d`. [Gebäudevertrag](adr/ADR-030-facility-condition.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter FacilityBoardTests \
  --output /tmp/editmode-p03-06-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-06-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-06.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-06.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-06.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-06.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-06-facilities
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-06-facilities
```

## Abnahme

Rezeption, Sanitär und Stellplatzanschluss entstehen aus der Definition.
Schmutz bleibt betriebsfähig, ein Defekt nicht. Pflege setzt auf sauber und
bucht nicht. Der Zustand bleibt nach dem Entladen des Anker-Chunks erhalten
und ist danach wieder in der Szene sichtbar. Kein Prefab liefert die Maße.
Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger, keinen Durst
und keinen Schlaf.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `FacilityBoardTests` 3/3 mit Exit 0, danach die Gesamtsuite
EditMode 278/278 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.105s. Berichte: `/tmp/editmode-p03-06-filter.xml`,
`/tmp/editmode-p03-06.xml`, `/tmp/playmode-p03-06.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
