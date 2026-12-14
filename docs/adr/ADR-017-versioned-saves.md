# ADR-017 – Versionierte lokale Spielstände

Status: technische Festlegung für P01-05. Die Weiterentwicklung läuft auf dem geprüften P01-04-Stand `00aa4f9`. ADR-006 bleibt der fachliche Vorschlag; dieser ADR legt den ersten umgesetzten Vertrag fest.

- Ein Spielstand entsteht an einer abgeschlossenen Spielminute. Der Echtzeitrest der laufenden Sitzung wird nicht gespeichert. Schema 1 speichert Katalog-Hash, Seed, Epoche, Minuten, Revision, zuletzt vergebene Entitäts-ID, Command-Sequenz, die Modliste, alle fünf Zufallsströme, Bestände, Journal, wartende Transfers, angenommene Command-IDs und Entitäten.
- Die Datei ist kanonisches UTF-8-JSON ohne überflüssige Leerzeichen. 64-Bit-Werte stehen als Dezimalzeichenketten. Der Header trägt Magic `CampingEmpire.Save`, die Schemaversion und SHA-256 über die kanonischen Body-Bytes. Die Prüfsumme erkennt Beschädigung und belegt keine Authentizität. Ein abweichendes Zukunftsschema wird vor der inhaltlichen Auslegung abgelehnt.
- Schema 0 ist die in diesem Paket festgelegte Vorgängerform aus Epoche, Minuten, Seed und Beständen. Die Migration ergänzt Revision 0, leere Command- und Entitätslisten, die Modliste `base` und die fünf Zufallsströme in ihrem Anfangszustand. Der aufrufende Katalog-Hash wird dabei gebunden. Die Quelldatei bleibt unverändert.
- Schema 1 akzeptiert ausschließlich die Mod-ID `base`. Weitere Mods blockieren das Laden, ohne eine gültige Generation zu überschreiben. Die Auflösung von Mod-Abhängigkeiten folgt in P01-06.
- Jeder Slot ist ein Verzeichnisname aus 1 bis 32 Kleinbuchstaben, Ziffern oder Bindestrichen unter einer bestehenden realen Wurzel. `autosave` ist der reservierte Autosave-Slot. Der Speicherort wird vor dem Schreiben auf die Wurzel und auf symbolische Links geprüft.
- Geschrieben wird `save.json.tmp` im selben Verzeichnis, danach erneut gelesen und geprüft. Erst dann ersetzt die bisherige `save.json` die eine Backup-Generation `save.json.bak`, und die Temp-Datei wird zur neuen `save.json`. Eine Temp-Datei ist nie eine ladbare Generation. Eine unlesbare aktuelle Datei ersetzt das Backup nicht; die nächste erfolgreiche Speicherung verschiebt sie nach `save.json.rejected`. Laden schreibt nicht.
- Der Zustands-Hash ist SHA-256 über `CampingEmpire.Save` und alle gespeicherten Felder. Er ist vom Headless-Fixture-Hash getrennt. `BinaryWriter` schreibt Zahlen Little Endian und Zeichenketten als UTF-8 mit Längenpräfix.

Keine Save-Oberfläche, kein Resortzustand und keine Build-Versionsmarke in Schema 1. Die Build-Marke folgt, wenn ein Spieler-Build sie verlässlich setzen kann.
