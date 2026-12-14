# P02-03 – Tarife und Quotes

Issue [#54](https://github.com/rygos/camping_empire/issues/54). Start auf
dem geprüften P02-02-Stand `57b4376`. [Quotevertrag](adr/ADR-021-tariffs-and-quotes.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter QuoteTests \
  --output /tmp/quote-results.xml --timeout 600 -- -nographics -logFile /tmp/quote-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-03.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p02-03.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-03-tariffs-quotes
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-03-tariffs-quotes
```

## Abnahme

EditMode prüft drei Nächte vom 1. bis 4. April: 2.800 Cent Platz, zwei
Erwachsene je 500 Cent und ein Hund 300 Cent ergeben 12.300 Cent vor Steuer
und Kurtaxe. Steuer und Kurtaxe stehen daneben und ändern diese 12.300 Cent
nicht. Die Abreise wird nicht berechnet. Saisonfaktoren gelten je Nacht nur
auf den Platzpreis; der 29. Februar bleibt Winter, der 1. Juni ist Sommer.
Die Referenzkarriere im April skaliert 2.800 Cent mit 6.500 Zehntausendsteln
auf 1.820 Cent. Rabatte runden je Zeile, die beste Priorität entscheidet,
nicht stapelbare Regeln verdrängen die übrigen, und die Kappung läuft in
Kalenderreihenfolge. Eine bestätigte Quote behält Cent, Hash und
Stornogebühr, wenn der Tarif danach steigt. Die Kanalprovision ist kein
Gastpreis. Zählerstände erzeugen Strom- und Wasserzeilen. Save-Schema,
Referenzkatalog und Journal bleiben unverändert. Reservierung, Nachfrage und
die Karte sind für dieses Paket NOT RUN.

## Prüfergebnisse

Implementierung `722f67a67337cc1dc40642b2f82545e1b6aa50d1`,
[PR #55](https://github.com/rygos/camping_empire/pull/55). Unity 6000.7.0f1
bestand im frischen Checkout EditMode 219/219 und PlayMode 1/1 jeweils mit
Exit 0. Die Status-IDs sind 61501945830 und 61502019385. XML-SHA-256
`3009d6812dc5c4e50d046c4d3c1d836187fb2de88f7ecf6bbcec3969cc97b2ac` und
`fc5341a54cc980c55e9d72287910f85e85effdf87b39fe00067684eab03cfe75`.
[Push-CI 49254902524](https://github.com/rygos/camping_empire/actions/runs/49254902524)
und [PR-CI 49254912750](https://github.com/rygos/camping_empire/actions/runs/49254912750)
bestanden. Der Repository-Validator meldete 0 Fehler und Python bestand 52/52.

Im Arbeitsbaum bestand der erste `QuoteTests`-Lauf 6/6 und endete danach mit
SIGSEGV. Die Wiederholung bestand 6/6 mit Exit 0, danach die Gesamtsuite
219/219 mit Exit 0. Private Berichte:
`TestResults/local-ci/722f67a67337cc1dc40642b2f82545e1b6aa50d1/`.
Reservierung, Nachfrage und die Karte bleiben NOT RUN.
