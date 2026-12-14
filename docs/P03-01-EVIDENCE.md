# P03-01 – FPS-Controller und Interaktionssystem

Issue [#62](https://github.com/rygos/camping_empire/issues/62). Start auf
dem geprüften P02-06-Stand `8e6b139`. [Präsenzvertrag](adr/ADR-025-first-person-presence.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter PlayerPresenceTests \
  --output /tmp/editmode-p03-01-filter.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p03-01-filter.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p03-01.xml --timeout 900 -- -nographics -logFile /tmp/editmode-p03-01.log
unity test . --editor-version 6000.7.0f1 --mode PlayMode \
  --output /tmp/playmode-p03-01.xml --timeout 600 -- -nographics -logFile /tmp/playmode-p03-01.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p03-01-player
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p03-01-player
```

## Abnahme

Gehen ist 150 cm in einer Sekunde, Rennen 450 cm. Der Blick dreht um die Hochachse
und klemmt die Neigung auf ±89°. Das Sichtfeld liegt zwischen 60° und 110°.
Eine Belegung ersetzt den Pfad und lehnt einen zweiten Nutzer derselben Taste ab.
Interaktion trifft nur ein Ziel in Reichweite und vor dem Blick. Ein blockiertes
Ziel nennt den Grund und lässt sich nicht benutzen. Der UI-Kanal blockiert
Bewegung und Interaktion. Der Spieler hat keinen Hunger, keinen Durst und keinen
Schlaf. Das Welt-Save-Schema bleibt 2. Referenzkarriere und Referenzkatalog
bleiben unverändert.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum bestand `PlayerPresenceTests` 13/13 mit Exit 0, danach die
Gesamtsuite EditMode 252/252 mit Exit 0 und PlayMode 1/1 mit Exit 0. Python
bestand 52/52 in 0.100s. Berichte: `/tmp/editmode-p03-01-filter.xml`,
`/tmp/editmode-p03-01.xml`, `/tmp/playmode-p03-01.xml`. Die frische
Checkout-Prüfung ist NOT RUN.
