# ADR-038 – Mähen und Heckenpflege

Status: technische Festlegung für P05-02. Die Weiterentwicklung läuft auf dem geprüften P05-01-Stand `d4f8a99`. ADR-037 bleibt der Auftrag. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Eine Fläche ist Rasen, Hecke, Laub oder Beet. Der Handmäher kürzt Rasen auf 40 mm, die Heckenschere kürzt Hecken auf 100 mm. Laub und Trockenheit gehen auf 0. Der Rechen räumt Laub, die Kanne gießt. Das falsche Werkzeug bleibt „Tool does not fit the patch.“
- Die Zeit folgt der Fläche: 30, 10, 20 und 15 m² pro Spielminute. Der Verbrauch folgt Fläche mal Überstand, 60 Einheiten je Stück. Dieselbe Fläche und dieselbe Höhe ergeben für Spieler und Mitarbeiter dieselbe Zeit, denselben Verbrauch und dieselbe Endhöhe.
- Nur die fertige Fläche wechselt auf das Schnittmaß. Nachbarflächen behalten ihre Höhe. Rasen wächst 1 mm je 60 Spielminuten, Hecken je 120, Laub je 90, ein Beet trocknet 1 mm je 45. Pause stoppt Wachstum und Arbeit.
- Ein Auftrag je Fläche. Die Fertigstellung kürzt genau einmal. Das Welt-Save-Schema bleibt 2. Keine neue Zufallsstrom-Kennung, keine Buchung, keine Änderung von Gast, Karte, Rezeption, Anreise, Karriere oder dem Auftragskern. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf. Der Spielstart bleibt unverändert. Der Bildschirm ist ein EditMode-UIDocument und hängt nicht am Spielstart. Die Balken sind nicht die Release-Optik.
