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

## Bisherige lokale Ergebnisse

Der erste `QuoteTests`-Lauf bestand 6/6 und endete danach mit SIGSEGV. Die
Wiederholung bestand 6/6 mit Exit 0. Die Gesamtsuite bestand EditMode 219/219
mit Exit 0. Python bestand 52/52 in 0.114s. Der Repository-Validator
meldete 0 Fehler. Die frische Checkout-Prüfung folgt auf dem Commit.
