# ADR-030 – Weltzustände und Gebäude

Status: technische Festlegung für P03-06. Die Weiterentwicklung läuft auf dem geprüften P03-05-Stand `72f439d`. Diese Festlegung steht nicht in der Entscheidungstabelle.

- Die Rezeption ist `base.reception`, 800 × 600 × 300 cm. Das Sanitärgebäude ist `base.sanitary`, 1200 × 800 × 300 cm. Der Stellplatzanschluss ist `base.pitch-hookup`, 40 × 40 × 100 cm. Diese Definition ist die einzige Geometrie. Ein Prefab ist keine zweite Wahrheit.
- Der Zustand ist `clean`, `dirty` oder `defect`. Schmutz bleibt betriebsfähig. Ein Defekt nicht. Pflege setzt Schmutz und Defekt auf sauber und bucht kein Geld. Ein sauberes Gebäude wird nicht erneut gepflegt. Ein defektes Gebäude wird nicht zusätzlich verschmutzt. Dieselbe Regel gilt für alle drei Arten.
- Die Grundfläche ist halb-offen und liegt auf der Wiese. Eine gemeinsame Kante ist erlaubt. Wasser, Straße und Wald liegen außerhalb. Der Anker-Chunk trägt den Welt-Eintrag. Entladen löscht den Zustand nicht. Die Szene zeichnet nur geladene Anker und liest den Zustand beim Zeichnen neu.
- Das Welt-Save-Schema bleibt 2. Der Zustand wird nicht gespeichert. Keine Änderung der Referenzkarriere oder des Referenzkatalogs. Kein neues Buchungsart-Enum und keine neue Zufallsstrom-Kennung. Keine Spielerbedürfnisse. Kein NavMesh. Das Graybox-Volumen ist nicht das Release-Aussehen.
