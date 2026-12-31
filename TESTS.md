# The Last Settlement · Essais de la version 1.1.0

[Paquet testé](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.1.0) · [Mesures et empreinte SHA-256](tests/resultats.json) · [Commandes et premier jour](README.md) · [English guide](README.en.md)

Les **57 tests C#** et les **28 scénarios de base dans Triforge** sont passés. Les premiers couvrent la simulation et les chiffres de combat. Les essais complémentaires couvrent les deux langues, les plans du premier jour, les commandes, les réglages, le son, les sauvegardes et la parade. Les parcours utilisent les entrées automatisées du moteur sur le paquet optimisé. Le jeu tourne avec ses règles habituelles.

| Partie terminée | Langue | Pas de simulation | Ennemis vaincus | Foyer à la victoire |
|---|---|---:|---:|---:|
| [Tour et six palissades](tests/parcours.py) · 5 nuits | FR | 35 663 | 33 | 222 / 300 |
| [Habitation et porte](tests/habitation.py) · 5 nuits | FR | 34 944 | 33 | 300 / 300 |
| [Plan guidé, tour](tests/guides.py) · 5 nuits avec le son | EN | 35 663 | 33 | 222 / 300 |
| [Plan guidé, maison](tests/guides.py) · 5 nuits avec le son | FR | 34 918 | 33 | 291 / 300 |
| [Campagne continue](tests/parcours.py) · 30 jours, deux parties | FR et EN | 216 365 | 298 | 248 / 300 |
| [Campagne avec ateliers](tests/ateliers.py) · 30 jours | FR | 214 799 | 300 | 220 / 300 |

## Compatibilité des moteurs

Le paquet a été compilé une seule fois avec l’API 14.41. Un premier test a utilisé Triforge 1.11.0 puis une deuxième série a utilisé [Triforge 1.13.0](https://github.com/Lejiww/Triforge/releases/tag/v1.13.0) et son API 14.42, dans une copie séparée. Sur chaque moteur, les 28 scénarios ont réussi. Le choix de la langue et des options, les plans, les entrées clavier, souris et manette virtuelle, les affrontements, le son et la lecture de sauvegardes 1.0.0 ont été rejoués.

Les 7 parties du tableau donnent des sauvegardes identiques entre moteurs après décodage JSON, y compris le texte et les valeurs de reprise. Les deux langues de la campagne continue comptent ici séparément. L’essai en temps réel de vingt minutes et les raccourcis Mac ont été vérifiés avec la version installée 1.11.0. Les mesures courtes des deux moteurs figurent dans [les résultats](tests/resultats.json).

## De l’écran titre au jour 6 avec une manette virtuelle

Le [parcours avec le son activé](tests/premiere.py) dure **20 min 49,0 s** à vitesse normale sur Triforge 1.13.0. La croix change la langue au titre. Start ouvre les fichiers et B confirme une nouvelle partie en anglais. RB et Y ouvrent les plans. Silas traverse une emprise, le temps repart puis s’arrête. Après la construction, le personnage s’approche de la tour pour y affecter Silas. Le foyer finit les cinq nuits à 300, 290, 300, 280 puis 148 points de vie. Le choix de poursuivre après la victoire mène au jour 6 avec 33 éliminations.

La relecture accélérée part d’un autre profil vierge. Elle reprend les trois actions du titre et les 32 pressions du val aux trames où le moteur les a détectées. Le moment de lecture d’un bouton peut varier légèrement avec le rendu. Le pilote vérifie le nom du bouton et sa période d’appui. Il conserve les instants de relâchement prévus. Les **128 écritures** correspondent dans l’ordre, fraction de pas comprise. Les deux sauvegardes finales sont identiques après décodage JSON.

Pour cet essai, le périphérique de sortie Wave d’OpenAL a écrit le son du processus dans un fichier stéréo à 48 kHz. Sur 1 248,1 secondes, aucun échantillon à pleine échelle et aucune coupure de 0,5 s sous −70 dBFS entre le début et la fin du signal. Mesure par fenêtres de 250 ms. Le niveau de crête vraie mesuré avec FFmpeg est de -3,5 dBTP. Ce contrôle porte sur le mixage numérique. La latence d’un casque ou de haut-parleurs reste à vérifier sur le matériel utilisé.

L’analyse du premier enregistrement a conduit à examiner le début des sièges. La tombée de la nuit et la première vague pouvaient déclencher deux fois le même son sur un seul pas. Les [tests de simulation](tests/Experience.cs) couvrent désormais les trente nuits et les effets simultanés. Sur les cinq nuits en temps réel, on a mesuré le niveau du fichier `alarme.wav` dans les 18 alertes de vague par corrélation. L’écart absolu entre la médiane des cinq alertes de première vague et celle des treize autres est de 0,05 dB, contre 5,92 dB avant la correction.

## Ce qui a été joué

- **Cinq nuits.** Une tour et six palissades utilisent les 12 bois et les 4 pierres de départ. Une fois la tour terminée, Silas prend son poste. Le foyer termine les cinq sièges à 300, 300, 282, 300 puis 222 points. Les réparations de jour expliquent le retour à 300. Les six sections sont devenues solides, puis franchissables après leur destruction. Les quatre sous-tuiles de chaque section ont été vérifiées dans le registre de collisions de Triforge.
- **Autre ouverture.** L’habitation et la porte coûtent 12 bois et 2 pierres. Maël rejoint les trois résidents après l’escorte du premier jour. La première aube est sauvegardée puis reprise. Deux gardes au sol et le personnage gagnent sans tour. Les deux stratégies ont été jouées sur la graine initiale.
- **Ouvertures guidées.** Deux autres parties repartent des profils du premier jour après la construction avec les plans proposés dans la roue. Le moteur a repris chaque sauvegarde au bon pas avec le son actif. Silas prend la tour dans la première partie. Dans la seconde, Maël rejoint le foyer. Ces deux parcours accélérés passent les cinq nuits sans nouvelle construction manuelle.
- **Campagne bilingue.** Le même parcours va de la fondation du village au jour 30 dans chaque langue. La victoire de la nuit 5 est suivie de la poursuite de la colonie. À la fin, l’état de la vallée, le point de reprise de l’aube et la fraction de pas sont identiques dans les deux langues. La comparaison écarte uniquement le message temporaire et sa langue, `Hint` et `HintEnglish`.
- **Campagne avec ateliers.** La partie repart de la victoire courte. Elle passe par le caveau, la famille, le commerce, la forge, le moulin et le bastion. L’épée passe de 18 à 28 dégâts. Les outils sont améliorés. Le moulin a ajouté 128 unités et 23 convois ont livré 138 bois. Alba accompagne le personnage au dernier jour. Les trois sceaux sont désactivés et le foyer survit. Une simulation vérifie que repousser le dernier assaut sans fermer la source ne suffit pas.

Le moteur a été lancé en accéléré pour les longues campagnes. Les durées de simulation excluent les pauses. Un autre parcours des cinq nuits a été chronométré d’une traite à vitesse normale. Les résultats distinguent les essais dans le moteur, l’inspection des captures et les tests C# indépendants.

## Vérifications ciblées

Les deux fiches du premier soir, [en français](Guides/premier-soir.svg) et [en anglais](Guides/first-night.svg), reprennent les emplacements des sauvegardes. Le [contrôle](tests/bilan.py) compare les bâtiments, leurs positions sur la grille et le coût des deux plans. Les raccourcis **C puis H** au clavier et **RB puis Y** à la manette virtuelle permettent de placer une tour, de l’annuler et de revenir au val avec le stock initial.

| Sujet | Résultat observé |
|---|---|
| [Plans du premier jour](tests/departs.py) | Deux aperçus sur la vallée en pause. Fermer sans confirmer laisse les 12 bois et les 4 pierres au dépôt. Maintenir la confirmation ne passe qu’un ordre. L’annulation rembourse. Silas traverse une emprise, le temps repart brièvement, puis il faut confirmer. Rémi termine les sept ouvrages ou la maison et la porte. Un autre parcours utilise seulement la souris. |
| [Réglages et navigation](tests/confort.py) | Le choix de l’anglais, les conseils désactivés, les effets réduits, les volumes et le repère reviennent après relance. Le journal ouvre la carte. Effacer le repère puis revenir au titre permet de retrouver la partie. Le pont peut être examiné sans dépense. |
| Postes et ordres | Les plans passent avant les réparations ordinaires. Une tour vide reste silencieuse. Silas affecté au pied de la tour rejoint le poste désigné. Une palissade entre lui et la cible bloque le tir. Deux chantiers annulés en pause rendent leur coût sans coup d’épée parasite. |
| [Combat](tests/duel.py) | Trois reprises du même assaut, même orientation et même commande de riposte. Le héros finit à **90, 98 puis 100** points de vie selon qu’il est exposé, en garde ou qu’il pare au dernier moment. Seule la troisième riposte élimine l’adversaire. Les simulations couvrent le délai de parade, la frappe anticipée et la charge rectiligne du chef, arrêtée par une palissade. |
| [Ressources et reprise](tests/excursions.py) | Une coupe donne trois bois portés et une souche. La réserve passe de 12 à 15 après relance et dépôt, pour une seule livraison. La sauvegarde rapide avec Maj + F1 puis le chargement avec F1 permettent de rejouer le dépôt. L’annulation d’un chantier entamé ne rend que le solde inutilisé. |
| Expédition pendant un siège | Dans la mine, le temps passe de 5 777 à 6 377 pas, soit 20 secondes. L’ennemi 9 passe de (472, 996) à (472, 536) avec 47 points de vie. Le troisième groupe arrive et le foyer passe de 300 à 250. En entrant 100 pas plus tôt, il en reste 270. |
| Reprise de combat | Au pas 6 040, deux groupes sont arrivés sur quatre. Un ennemi reste actif. La nouvelle instance reprend l’état complet et sa fraction de pas, fait apparaître les deux groupes restants puis compte quatre éliminations. |
| Défaite | La première défaite et le redémarrage complet ont été exercés. Dans un autre profil, la nuit 1 est gagnée et le foyer tombe la nuit suivante. Fermer, relancer, annuler une première fois puis confirmer **Réessayer le jour 2** conserve le premier jour et restaure l’aube attendue. |
| Pont et circulation | Le levage attend le départ des pieds du tablier. Le convoi retrouve sa route. Un assaillant isolé à l’est peut percer une enceinte puis revenir par le sud. Une créature volante traverse directement. Les huit itinéraires ont été vérifiés sur cinq graines. |
| [Entrées et écrans](tests/commandes.py) | Formats 16:9 et 16:10, trois emplacements, création puis reprise du deuxième sans création du premier. Le pilote virtuel exerce clavier, souris, croix, stick, RB, View et Start. En pause de construction, l’horloge reste fixe. Bouclier et RB changent de cible face au pin et au buisson voisins. |
| [Audio](tests/ambiance.py) | Triforge accepte les trois musiques et les cinq ambiances, y compris au bord de la rivière, dans la mine, à la première attaque et au siège du chef. Les [niveaux des actions et des alertes](tests/options.py) passent à 0 et 1, puis à 2 et 1 après relance. |
| [Migration 1.0.0](tests/migration.py) | La version précédente a créé la sauvegarde d’essai. À la première ouverture du nouveau profil, les fichiers ordinaires reconnus ont été copiés. La partie reprend avec la même empreinte. L’ancien dossier reste intact, les états rapides y restent, la réinstallation ne recopie rien. L’option `--fresh` crée un profil vierge. |
| [Anciennes parties](tests/versions.py) | Les profils automatisés de la 1.0.0 ont fourni trois cas supplémentaires. La nouvelle version en anglais a repris le cinquième siège et vaincu le chef, poursuivi une victoire courte au jour 6 avec création du point de reprise et rouvert la victoire du jour 30. Les empreintes de reprise coïncident et les fichiers 1.0.0 sont inchangés. |

## Chronométrage

Un pas du val vaut 1/30 de seconde. Le moteur vise 60 mises à jour par seconde. La roue et la pose libre ralentissent la simulation au cinquième de sa vitesse. Les bilans arrêtent l’horloge. Les captures, l’ouverture du monde et les pauses font partie du temps réel. Les essais de cadence sont réalisés avec le son désactivé. Des parcours séparés activent l’audio.

La [partie chronométrée](tests/duree.py) a duré **20 min 16,3 s** du lancement à la fermeture. Dans le val, 35 663 pas correspondent à **19 min 48,8 s**. Le chef est tombé à la cinquième nuit. L’état final, le point de reprise et la fraction de pas sont identiques à ceux du parcours accéléré. Le même résultat est obtenu après fermeture au pas 25 712 du jour 4 et reprise dans un autre processus.

Les **128 écritures comparées** ont la même empreinte, dans le même ordre, dans les trois parcours. La sauvegarde supplémentaire à la fermeture du jour 4 correspond au chargement du deuxième processus.

Le mod compte ses rappels de dessin par séries de 300 mises à jour. Il en a mesuré 242 sur la partie entière, dont 241 à 58 dessins par seconde ou plus et 0 sous 35. Les séries sont classées selon la phase à la fin de la fenêtre. Les durées des rappels du mod excluent le reste du travail du moteur. La cadence de présentation de l’écran et les performances sur d’autres machines peuvent différer.

| Parcours à 1 280 × 720 | Dessins | Durée observée (s) | Dessins/s | Calcul moyen (ms) | Dessin moyen (ms) |
|---|---:|---:|---:|---:|---:|
| Cinq nuits, ensemble | 72 488 | 1 210,720 | 59,87 | 0,014 | 1,934 |
| Journée | 44 943 | 750,401 | 59,89 | 0,013 | 1,792 |
| Crépuscule | 8 996 | 149,993 | 59,98 | 0,013 | 2,024 |
| Nuit | 18 549 | 310,326 | 59,77 | 0,017 | 2,233 |
| Extrait A, jour 1 | 1 200 | 20,012 | 59,96 | 0,014 | 1,956 |
| Extrait A, siège 5 | 1 200 | 20,002 | 59,99 | 0,015 | 2,145 |
| Extrait B, jour 1 | 1 200 | 20,014 | 59,96 | 0,016 | 2,067 |
| Extrait B, siège 5 | 1 200 | 20,001 | 60,00 | 0,016 | 2,854 |

Les [deux paires d’extraits](tests/performance.py) excluent la série d’ouverture et utilisent les quatre suivantes. Pour la [comparaison d’affichage](tests/affichage.py), le moteur a reçu les mêmes commandes à partir de la même sauvegarde de nuit. L’état final en pause et les trois sauvegardes automatiques ont été comparés. Les dimensions mesurées proviennent des PNG rendus par le moteur.

| Essai | Définition demandée | Limite demandée | Capture mesurée | Dessins/s |
|---|---|---:|---|---:|
| A | 1280 × 720 | 60 | 1280 × 720 | 59,72 |
| B | 1280 × 720 | 120 | 1280 × 720 | 119,34 |
| C | 800 × 450 | 60 | 800 × 450 | 59,89 |
| D | 1280 × 720 | 60 | 1280 × 720 | 59,73 |

## Environnement et limites

- MacBook Air M2, 16 Go, macOS 27.2.1 (26B131), arm64. Triforge.app 1.11.0, API 14.41, données USA importées localement. Fenêtre 1 280 × 720 par défaut, 60 i/s, synchronisation verticale et lissage désactivés.
- SDK .NET 9.0.321, cible net9.0. Python 3.13 et ImageMagick 7.1.2-21 pour les pilotes et les captures. Contrôle supplémentaire du lanceur avec Python 3.9.6.
- La vallée de 64 × 64 cases s’étend sur quatre cellules du monde. Le jeu compose ses graphismes en mémoire à partir du profil après l’ouverture du monde. Le contrôle relève **132 motifs et zéro substitution**. Les positions sont dans [assemblages.json](Content/assemblages.json) et les dimensions dans [equilibre.json](Content/equilibre.json). La simulation conserve les habitants, leurs tâches et les assauts actifs pendant les explorations.
- Les captures examinées couvrent les deux langues, le jour, la nuit, les menus et les écrans de fin. Les [chiffres de combat](Source/Rendu/Impacts.cs) utilisent leurs propres pixels et distinguent les pertes des gains. Les 23 caractères non ASCII du texte source figurent dans les deux polices d’interface des deux moteurs.
- Sur ce Mac, le pilote graphique signale `GLD_TEXTURE_INDEX_2D` au démarrage. Le même avertissement apparaît une fois avec un dossier de mods vide, avec Triforge 1.11.0 comme avec 1.13.0. Les deux lancements sans mod se ferment normalement et les captures du mod montrent les scènes attendues.
- La manette virtuelle ne mesure ni les vibrations ni la course de gâchettes physiques. Aucun essai sur un autre système ou une autre région du jeu d’origine.
- La compilation passe sans avertissement C#. Le conditionneur `TFPACK` signale l’absence de licence et de captures de catalogue. Aucune licence de redistribution supplémentaire n’a été choisie. Le paquet contient le manifeste et 30 fichiers vérifiés. Les deux archives excluent les données du jeu d’origine, les profils, les captures et les fichiers de développement privés.

## Reproduire les essais

Le SDK .NET 9 suffit pour la simulation. Pour tester dans le moteur, installer Triforge dans Applications, importer sa copie d’origine et conserver le SDK dans le PATH. Depuis le projet décompressé, les commandes suivantes compilent, exécutent puis vérifient le paquet.

```sh
./scripts/developper.sh tests
./scripts/developper.sh cli
./scripts/developper.sh publier
python3 -B scripts/controler.py
python3 -B scripts/plans.py --check
./Play.command --tester
./Jouer.command --tester
python3 -B tests/profil.py
```

Le mode [cli](tests/cli.py) lance `dotnet build` puis `dotnet run --no-build --no-launch-profile` et vérifie l’image 480 et la création d’une sauvegarde. Le mode `publier` exécute `dotnet publish -p:PublishProfile=Triforge`. Pour mesurer exactement le fichier distribué, utiliser celui de l’archive complète dans `dist/` après préparation du SDK. Les raccourcis avec `--tester` lancent deux fois l’application installée sur une partie temporaire.

Utiliser un préfixe inédit et garder les assertions Python actives. Les pilotes créent leurs propres profils sous `.triforge/runs/`. Les journaux de validation se trouvent sous `.triforge/validation/`. Pour les contrôles de migration, placer [l’ancien paquet](https://github.com/speccy88/TheLastSettlement/releases/download/v1.0.0/TheLastSettlement-1.0.0.tfmod) dans `dist/`. Une série 1.0.0 déjà vérifiée permet de réutiliser son préfixe pour `ancien` et de sauter le deuxième appel à `verifier.py`.

```sh
serie="val$(date +%Y%m%d-%H%M%S)"
paquet="dist/TheLastSettlement-1.1.0.tfmod"
python3 -B tests/verifier.py "$serie"
python3 -B tests/confort.py "$serie" "$paquet"
python3 -B tests/departs.py "$serie" "$paquet"
python3 -B tests/departs.py "$serie" "$paquet" --touches
python3 -B tests/guides.py "$serie" "$paquet"
python3 -B tests/options.py "$serie-sons" "$paquet"
python3 -B tests/duel.py "$serie" "$paquet"
python3 -B tests/ambiance.py "$serie" "$paquet"
python3 -B tests/parcours.py "$serie-campaign-en" 30 --english "$paquet"
original="dist/TheLastSettlement-1.0.0.tfmod"
python3 -B tests/migration.py "$serie-old" "$original"
ancien="$serie-100"
python3 -B tests/verifier.py "$ancien" --pack "$original"
python3 -B tests/versions.py "$ancien" "$serie" "$original" "$paquet"
python3 -B tests/performance.py "$serie-bis-" "$paquet"
python3 -B tests/affichage.py "$serie" "$paquet"
python3 -B tests/duree.py "$serie-fast" "$paquet"
python3 -B tests/duree.py "$serie-pause4" "$paquet" --pause-jour4
python3 -B tests/duree.py "$serie-suite4" "$paquet" --reprendre "$serie-pause4"
python3 -B tests/duree.py "$serie-chrono" "$paquet" --live
python3 -B tests/bilan.py "$serie" --chrono "$serie-chrono" --bis "$serie-bis-" --sortie tests/resultats.json
python3 -B scripts/distribuer.py
```

Le pilote `duree.py` exécute la même séquence en accéléré, en deux processus avec une interruption dix secondes avant le quatrième crépuscule, puis à vitesse normale. À la reprise, il recale les commandes sur l’heure de la sauvegarde. Le bilan compare les empreintes dans l’ordre en retirant seulement l’écriture supplémentaire de la pause.

Pour refaire la comparaison des moteurs, définir `TLS_TEST_ENGINE` avec le chemin absolu du deuxième **exécutable du jeu** (sur Mac, `Triforge.app/Contents/Resources/Triforge/Triforge`). Cette variable est lue uniquement par le pilote de test. Les données d’origine restent celles de la copie SDK. Après avoir indiqué le chemin, reprendre les variables de la première série et exécuter ces commandes.

```sh
autre="$serie-bis-moteur"
(
    set -e
    export TLS_TEST_ENGINE
    test -x "$TLS_TEST_ENGINE"
    python3 -B tests/verifier.py "$autre" --pack "$paquet"
    python3 -B tests/confort.py "$autre" "$paquet"
    python3 -B tests/departs.py "$autre" "$paquet"
    python3 -B tests/departs.py "$autre" "$paquet" --touches
    python3 -B tests/guides.py "$autre" "$paquet"
    python3 -B tests/options.py "$autre-sons" "$paquet"
    python3 -B tests/duel.py "$autre" "$paquet"
    python3 -B tests/ambiance.py "$autre" "$paquet"
    python3 -B tests/parcours.py "$autre-campaign-en" 30 --english "$paquet"
    python3 -B tests/versions.py "$ancien" "$autre" "$original" "$paquet"
    python3 -B tests/premiere.py "$autre-titre" "$paquet" --live
    python3 -B tests/premiere.py "$autre-relecture" "$paquet" --reference "$autre-titre"
)
python3 -B tests/bilan.py "$serie" --chrono "$serie-chrono" --bis "$serie-bis-" --comparer "$autre" --manette "$autre-titre" "$autre-relecture" --sortie tests/resultats.json
```

Le [contrôle du paquet](scripts/controler.py) vérifie les noms, les empreintes, l’état optimisé du binaire et les ressources. Le [script de distribution](scripts/distribuer.py) contrôle le contenu décompressé de chaque archive. Le fichier `SHA256SUMS.txt` publié permet de vérifier les trois téléchargements dans un même dossier avec `shasum -a 256 -c SHA256SUMS.txt`.
