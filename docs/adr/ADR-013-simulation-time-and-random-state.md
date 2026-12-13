# ADR-013 – Spielzeit, Zufallszustand und IDs

Status: technische Festlegung für P01-01. Baut auf ADR-003 und ADR-008 auf.

- Ein Szenario gibt den Startzeitpunkt als minutengenauen gregorianischen Kalenderwert ohne Zeitzone vor. Der Kern hält die seitdem verstrichenen Spielminuten als `long`. Monatswechsel, Schaltjahre und Jahreswechsel hängen damit allein vom Szenario ab.
- Der Treiber in der Anwendung rechnet in ganzzahligen `TimeSpan`-Ticks. Die Voreinstellung ist eine reale Sekunde pro Spielminute bei 1×. Ein Host kann jeweils eine fällige Minute abarbeiten und Rückstand für den nächsten Durchlauf stehen lassen. Pause behält bereits angesammelten Rückstand und Bruchteile bei. Zeit während der Pause erhöht den Rückstand nicht.
- Jeder Zufallsstrom hat eine feste numerische Subsystem-ID und einen eigenen 64-Bit-Zustand. Der Szenario-Seed und die ID bestimmen den Startzustand. Die SplitMix64-Ausgabefunktion und die IDs gehören zum Replay-Vertrag. Der Algorithmus ist aus der gemeinfreien Referenz von Sebastiano Vigna abgeleitet. [SplitMix64-Referenz und Lizenz](https://prng.di.unimi.it/splitmix.c)
- Weltlokale IDs sind positive `long`-Werte. Der gespeicherte Höchstwert bestimmt die nächste ID. Kanonischer Durchlauf nach aufsteigender numerischer ID. `0` kennzeichnet einen leeren ID-Zähler.

P01-05 kann Szenario-Epoche, Spielminuten, Zufallszustände nach Subsystem und zuletzt vergebene ID übernehmen. Der Zeitrest aus der Echtzeitsteuerung gehört zur laufenden Sitzung. Ein Spielstand entsteht an einer vollständig verarbeiteten Minutengrenze. Das Paket führt noch kein Spielstandformat ein.
