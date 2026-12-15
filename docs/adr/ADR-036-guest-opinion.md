# ADR-036 – Zufriedenheit, Beschwerde, Review

Status: technische Festlegung für P04-06. Die Weiterentwicklung läuft auf dem geprüften P04-05-Stand `17f7ab8`. ADR-031 bleibt der Gast, ADR-035 die Zonenkarte. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Ein Aufenthalt beginnt bei 1000. Jede Minute Wartezeit über der Erwartung kostet 10. Schmutz kostet 200, Lärm 150 und fehlendes WLAN 100, jeweils nur wenn der Gast das Bessere erwartet hat. Zwei Orte addieren die Abzüge. Der Wert bleibt zwischen 0 und 1000. Die Wiederkehr ist derselbe Wert in Basispunkten und wird nicht gewürfelt. Schlechterer Service senkt damit Wert und Wiederkehr im direkten Vergleich.
- Gründe stehen in fester Reihenfolge: Wartezeit, Hygiene, Lärm, WLAN. Ein Grund erscheint einmal, auch wenn zwei Orte ihn auslösen. Ein Aufenthalt erhält genau eine Bewertung. Eine zweite Bewertung und eine spätere Erfahrung bleiben „Stay already has a review.“ Die Bewertung hängt nicht am Profil.
- Die Beschwerde speichert denselben Gast und den erlebten Ort. Ein zweiter Eintrag bleibt „Stay already has a complaint.“ Ohne Erlebnis bleibt „Place was not experienced.“
- Das Save-Schema bleibt 2. Keine neue Zufallsstrom-Kennung, keine Buchung, kein Weg, keine Änderung von Gast, Karte, Rezeption, Anreise, Quote, Reservierung, Journal oder Karriere. Der Haushaltsbeutel bleibt 0. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf. Der Spielstart bleibt unverändert. Der Bildschirm ist ein EditMode-UIDocument und hängt nicht am Spielstart.
