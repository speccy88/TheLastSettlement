# Présentation du paquet

L’icône de 256 × 256 pixels et la bannière de 1 680 × 480 pixels sont dessinées par [Frontispice.cs](../Source/Rendu/Frontispice.cs). Le script [identite.sh](../scripts/identite.sh) les régénère sans démarrer le moteur ni charger les données de jeu du joueur.

Le modèle officiel de Triforge lit les métadonnées dans [package.json](package.json) et [TheLastSettlementMod.cs](../TheLastSettlementMod.cs). Le paquet testé est distribué tel quel sur [GitHub](https://github.com/speccy88/TheLastSettlement/releases). Ses champs de catalogue facultatifs pour le site et la licence restent vides. Les captures des tests sont exclues du dépôt et des archives.

Pour produire le fichier jouable, exécuter `./scripts/developper.sh publier` à la racine du projet. La commande vérifie les entrées et les empreintes du paquet avant d’en placer une copie dans `dist/`. Voir [le guide de jeu](../README.md) et [le protocole de validation](../TESTS.md).
