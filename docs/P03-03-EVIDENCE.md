# P03-03 – Freies Bauen und Parzelleneditor

Issue [#66](https://github.com/rygos/camping_empire/issues/66). Start auf
dem geprüften P03-02-Stand `79df644`. [Parzellenvertrag](adr/ADR-027-parcel-editor.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter SitePlanTests \
  --output /tmp/editmode-p03-03-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-03-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-03.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-03.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-03.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-03.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-03-parcels
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-03-parcels
```

## Abnahme

17° bleibt 17°. Das Raster setzt dieselbe Drehung auf 15° und den Drehpunkt auf
1 m. Eine überlappende Fläche, eine Fläche außerhalb des Pacht-Rechtecks und ein
Preis über dem Bankguthaben werfen, ohne die Bank zu verändern. Eine gültige
Platzierung bucht einmal manuell auf `build` und die Bank. Vorschau und Ghost
buchen nicht. Das Welt-Save-Schema bleibt 2. Der Spieler hat keinen Hunger,
keinen Durst und keinen Schlaf. Referenzkarriere und Referenzkatalog bleiben
unverändert.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `SitePlanTests` 5/5 mit Exit 0, danach die Gesamtsuite
EditMode 262/262 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python bestand 52/52
in 0.102s. Berichte: `/tmp/editmode-p03-03-filter.xml`,
`/tmp/editmode-p03-03.xml`, `/tmp/playmode-p03-03.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
