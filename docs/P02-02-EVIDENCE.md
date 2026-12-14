# P02-02 – Doppelte Buchführung

Issue [#52](https://github.com/rygos/camping_empire/issues/52). Start auf
dem geprüften P02-01-Stand `7bbc0ad`. [Buchungsvertrag](adr/ADR-020-double-entry-ledger.md)

## Prüfbefehle

Im Projektverzeichnis. `UNITY_EDITOR` ist der gepinnte Editor.

```sh
python3 tools/ci/validate.py
python3 -m unittest discover -s tools/ci -p 'test_*.py'
unity test . --editor-version 6000.7.0f1 --mode EditMode --filter LedgerTests \
  --output /tmp/ledger-results.xml --timeout 600 -- -nographics -logFile /tmp/ledger-editor.log
unity test . --editor-version 6000.7.0f1 --mode EditMode \
  --output /tmp/editmode-p02-02.xml --timeout 600 -- -nographics -logFile /tmp/editmode-p02-02.log
```

Die frische Prüfung des Commits läuft über:

```sh
python3 tools/ci/local_unity.py --mode EditMode --publish --ref refs/heads/core/p02-02-double-entry
python3 tools/ci/local_unity.py --mode PlayMode --publish --ref refs/heads/core/p02-02-double-entry
```

## Abnahme

EditMode prüft das Journal in Cent. Eine Karriere über 100 Cent bleibt bei
100 Cent Bank und −100 Cent Eigenkapital; ein zweites Öffnen verändert das
erste Journal nicht. Dieselbe Bank ergibt denselben Ledger-Hash, eine andere
Bank einen anderen. Anzahlung 10.000 Cent, Rechnung 15.000 Cent, Teilzahlung,
überhöhte Zahlung und doppelte Geschäftsvorfall-ID folgen den Beispielen aus
ECONOMY. Steuer auf 10.000 Cent bei 1.900 Basispunkten ist 1.900 Cent;
5 Cent ergibt 1, 1 Cent ergibt 0, −5 Cent ergibt −1. Kurtaxe bleibt
Verbindlichkeit und wird von der Bank abgeführt. Eine abgelehnte Zahlung
verbraucht die ID nicht. Gegenbuchungen lassen die Ursprungszeile stehen.
Darlehen ist kein Ertrag, Tilgung kein Aufwand, Abschreibung kein
Geldabfluss. Tages- und Monatsabschluss sperren nur die letzte Minute in
Kalenderreihenfolge. Überlauf, Negativbestand und unausgeglichene Buchungen
werden abgelehnt. Save-Schema und Referenzkatalog bleiben unverändert.
Quotes, Reservierung, Nachfrage und die Karte sind für dieses Paket NOT RUN.

## Bisherige lokale Ergebnisse

Im Arbeitsbaum fiel der erste `LedgerTests`-Lauf mit 7/8 aus, weil die
Ertragsprüfung die Rechnung bereits enthielt. Der zweite Lauf fing eine
wiederholte Zahlungs-ID erst an der Betragsprüfung. Die ID wird seitdem
zuerst geprüft. Danach bestand `LedgerTests` 8/8 und die Gesamtsuite
EditMode 213/213, beide mit Exit 0. Python bestand 52/52 in 0.113s. Der
Repository-Validator meldete 0 Fehler. Die frische Checkout-Prüfung folgt
auf dem Commit.
