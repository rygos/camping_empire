# ADR-039 – Reinigung und Müll

Status: technische Festlegung für P05-03. Die Weiterentwicklung läuft auf dem geprüften P05-02-Stand `ba7088e`. ADR-037 bleibt der Auftrag, ADR-030 der Gebäudezustand. Diese Festlegung steht nicht in der Entscheidungstabelle.

- WC, Dusche und Unterkunft tragen einen eigenen Schmutzwert und einen Mülleimer mit vier Plätzen. Der Reinigungspunkt `point.wash` hält Mittel und Säcke. Eine Reinigung dauert 15 Spielminuten und verbraucht ein Mittel. Ein Abtransport dauert 10 Spielminuten und verbraucht einen Sack. Spieler und Mitarbeiter nutzen dieselbe Regel.
- Schmutz fällt bei der Fertigstellung auf 0 und nur in diesem Raum. Eine zweite Reinigung bleibt „Room needs no care.“ und verbraucht nichts weiter. Ohne Mittel bleibt der Claim „Material is short.“ und der Schmutz bleibt.
- Ein voller Eimer erzeugt genau einen Abtransport. Weiterer Müll bleibt „Bin is full.“ und erzeugt keinen zweiten Auftrag. Der Nachbarraum bleibt unberührt. Pause stoppt die Arbeit.
- Das Welt-Save-Schema bleibt 2. Keine neue Zufallsstrom-Kennung, keine Buchung, keine Änderung von Gast, Karte, Rezeption, Anreise, Karriere, Fläche oder dem Auftragskern. Der Gebäudezustand aus ADR-030 bleibt unverändert. Der Spieler hat keinen Hunger, keinen Durst und keinen Schlaf. Der Spielstart bleibt unverändert. Der Bildschirm ist ein EditMode-UIDocument und hängt nicht am Spielstart. Die Balken sind nicht die Release-Optik.
