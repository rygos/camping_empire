# ADR-037 – WorkOrder-Kern

Status: technische Festlegung für P05-01. Die Weiterentwicklung läuft auf dem geprüften P04-06-Stand `cbba10a`. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Ein Auftrag ist offen, übernommen, in Arbeit, fertig oder abgebrochen. Spieler und Mitarbeiter folgen derselben Regel. Der erste Claim gewinnt. Der zweite bleibt „Order is already claimed.“ Ein Akteur hält höchstens einen Auftrag. Die höhere Priorität steht in der offenen Liste vorn. Die falsche Qualifikation, ein belegtes Werkzeug und zu wenig Material lehnen den Claim ab.
- Fortschritt sind Restminuten. Pause stoppt physische Arbeit und die Lease. Übernehmen, Abgeben und Abbruch bleiben in der Pause erlaubt. Ein Save mitten in der Arbeit stellt Rest, Akteur, Uhr und Pause wieder her. Abgeben oder eine abgelaufene Lease setzt den Auftrag auf offen und behält den Rest. Die Lease dauert 120 Minuten ab dem Claim.
- Fertigstellung bei Rest 0 schreibt genau eine Ausgabe und verbraucht das reservierte Material einmal. Weitere Zeit ändert daran nichts. Abbruch nennt einen Grund und gibt Werkzeug und Material frei, ohne Ausgabe.
- Das Welt-Save-Schema bleibt 2. Keine neue Zufallsstrom-Kennung, keine Buchung, keine Änderung von Gast, Karte, Rezeption, Anreise oder Karriere. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf. Der Spielstart bleibt unverändert. Der Bildschirm ist ein EditMode-UIDocument und hängt nicht am Spielstart.
