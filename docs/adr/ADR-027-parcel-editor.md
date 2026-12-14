# ADR-027 – Parzelleneditor

Status: technische Festlegung für P03-03. Die Weiterentwicklung läuft auf dem geprüften P03-02-Stand `79df644`. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Das bebaubare Land ist das halboffene Rechteck x [76800, 86800) × z [51200, 61200) cm. Das sind 100 m × 100 m und damit dieselbe 10.000 m² wie die Referenzpacht. Der Startpunkt liegt darin. Der Rest der Karte ist kein Eigentum. Es gibt keine realen Ortsnamen.
- Eine Parzelle ist ein streng konvexes Polygon mit drei bis acht Ecken, gegen den Uhrzeigersinn, in Zentimetern um den Drehpunkt. Positive Drehung läuft von Norden nach Osten, dieselbe Richtung wie die First-Person-Präsenz. Die Ecken nutzen dieselbe Ganzgrad-Sinustabelle. 17° bleibt 17°. Das Raster ist 1 m und 15°. 17° im Raster wird 15°. Halbe Schritte runden von null weg. Geteilte Kanten gelten nicht als Überlappung.
- Die Fläche wird im lokalen Polygon gemessen. Der Satz ist 3.000 Cent je m², mindestens 20 m² und höchstens 200 m², und die Fläche muss in ganzen Cent aufgehen. Die Standardfläche 6 m × 10 m kostet 180.000 Cent. Der Betrag kommt aus dieser Fläche, nicht aus dem Command.
- `PlaceParcelCommand` ist die einzige Buchung. Überlappung, Land außerhalb und ein höherer Preis als das Bankguthaben werfen vor der Buchung. Eine gültige Buchung belastet `build` und die Bank mit einer vorhandenen manuellen Buchung. Vorschau und Ghost buchen nicht. Das Welt-Save-Schema bleibt 2.
- Die Planerkamera steht 12 m über dem Drehpunkt und blickt senkrecht nach unten. Der Ghost trägt keinen Collider und keinen AudioListener. Menü und First-Person-Start bleiben unverändert. NavMesh, Wetter, Genehmigung, Bauzeit und Abriss folgen später. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf.

Keine Änderung der Referenzkarriere und kein neues Buchungsart-Enum.
