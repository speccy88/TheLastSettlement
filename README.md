![Le val de Saule à la tombée de la nuit](Package/banner.png)

# The Last Settlement

[**Télécharger le mod 1.1.0**](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0.tfmod) · [Archive Mac](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-complet.zip) · [Notes et empreintes](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.1.0) · [English guide](README.en.md)

**Garde le feu du village en vie pendant cinq nuits.** Trois habitants, une maison endommagée et 150 secondes de jour pour préparer la défense. Tes quatre dernières pierres suffisent à bâtir une tour ou à réparer le pont. Iris et Jo t’attendent sur l’autre rive. Les pillards aussi.

Le premier défi dure environ 20 minutes. À la cinquième aube, choisis **Poursuivre** pour garder tes habitants, tes constructions et tes réserves jusqu’au jour 30. Le village vit et subit les assauts pendant tes expéditions dans la mine.

Jeu solo en français et en anglais pour **Triforge**. Il te faut **ta propre copie originale d’*A Link to the Past***. Le même paquet a permis de terminer la campagne avec Triforge 1.11.0 et [1.13.0](https://github.com/Lejiww/Triforge/releases/tag/v1.13.0) sur un Mac M2 avec la version américaine du jeu. Le [carnet des essais](TESTS.md) décrit les parcours automatisés et les limites des mesures.

## Installer et choisir sa langue

1. [Télécharge Triforge](https://lejiww.github.io/triforge/) et importe ta copie du jeu dans le lanceur. Crée un **profil dédié** lié à cette copie, sans autre mod de campagne. Le paquet fonctionne seul.
2. Dépose [TheLastSettlement-1.1.0.tfmod](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0.tfmod) sur le lanceur pour l’ajouter à la bibliothèque. Dans **Mes mods**, choisis **Installer** sur la ligne de **The Last Settlement**, puis sélectionne ton nouveau profil. Démarre ce profil. Le [guide de Triforge](https://lejiww.github.io/triforge/play/installing-mods.html) détaille les deux étapes.
3. Sur l’écran titre, choisis **Français** ou **English** avec les flèches gauche et droite ou à la souris. Appuie sur **Entrée** ou **Start** pour ouvrir les trois emplacements. La langue peut aussi être changée en cours de partie dans le conseil du village.

**Sur Mac**, après l’import du jeu, tu peux aussi décompresser toute [l’archive complète](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-complet.zip). Il te faut Triforge.app dans Applications et Python 3.9 ou plus récent. Les deux raccourcis utilisent les mêmes sauvegardes.

- **Jouer.command** ouvre le premier emplacement dans la langue du profil. Si ce raccourci crée le profil, il démarre en français. Lance `./Jouer.command --choisir` pour choisir ta colonie depuis l’écran titre.
- **Play.command** ouvre le titre en anglais et initialise les nouveaux profils en anglais. Tu peux choisir l’un des trois emplacements ou changer de langue avant de jouer.
- `./Jouer.command --installer` prépare le profil **The Last Settlement 1.1** sans démarrer le jeu. Le réglage de départ est une fenêtre 1 280 × 720 limitée à 60 images par seconde.

Le paquet contient le code du mod, les règles, les recettes d’assemblage, ses sons et deux illustrations. Triforge fournit les graphismes de ta copie du jeu en mémoire. La ROM, les ressources d’origine, les sauvegardes et le moteur restent sur ta machine.

## Commandes

Les indications s’adaptent à la dernière commande utilisée. Voici les boutons physiques du profil Xbox par défaut. **H** ou **Menu → Guide et commandes** donne accès aux conseils du premier soir sans faire avancer la partie.

| Action | Clavier | Manette | Souris |
|---|---|---|---|
| Marcher | Flèches | Stick gauche ou croix | Maintenir le clic gauche vers la destination |
| Agir ou confirmer | X | B | Cliquer sur la cible proche, l’indication ou le choix |
| Changer de cible | T | Maintenir X et appuyer sur RB | Molette |
| Frapper ou revenir | Z | A | Clic droit |
| Lever le bouclier | A | X ou LT | Bouton central |
| Ouvrir ou fermer la roue | C ou V | RB ou RT | Bâtir |
| Plans du premier soir | H dans la roue | Y dans la roue | Plans du premier soir |
| Choisir un plan | Flèches puis X, ou 1 à 6 | Stick puis B | Cliquer sur une icône |
| Tracer une enceinte | Maintenir X et une flèche | Maintenir B et une direction | Glisser avec le clic gauche |
| Annuler le dernier chantier pendant la pose | U | X | Annuler |
| Suspendre le temps ou reprendre | Espace | Back / View | Pause ou Reprendre |
| Carte et itinéraire | G | LB | Carte |
| Sac et carnet de route | I ou S | Y | Compteurs de ressources |
| Habitants | J | Roue, à gauche | Compteur des habitants |
| Cloche et rapport des éclaireurs | R | Roue, en haut à gauche | Horloge ou Cloche |
| Passer au crépuscule | N puis X | Cloche → Faire venir le crépuscule | Confirmer dans la cloche |
| Conseil du village | Entrée | Start | Menu |
| Sauvegarder | K | Conseil → Sauvegarder | Menu → Sauvegarder |
| Ateliers de campagne | A dans la roue | X dans la roue | Ateliers |

La roue et la pose des plans ralentissent le temps à un cinquième de sa vitesse. La carte, le conseil, les fiches et le sac le suspendent. Le saut au crépuscule fait perdre le temps de travail restant. Dans **Options**, règle séparément la musique, les sons du val, les actions et les alertes. Tu peux aussi désactiver les conseils et réduire les effets de mouvement et de lumière.

## Premier jour

![Au départ près du feu, place une tour à l’est avec six palissades au sud, ou une maison et une porte.](Guides/premier-soir.svg)

**Essaie un plan sur le terrain.** Près du feu, ouvre la roue avec **C** et choisis **Plans du premier soir** avec **H**, le bouton du haut ou **Y** sur une manette Xbox. Tu peux examiner les deux propositions en pause. Confirme chaque chantier séparément. Si un habitant occupe le terrain, **Laisser passer** relance le temps pour deux secondes au maximum. Tu peux annuler un chantier inachevé, quitter en cours de route ou construire librement.

Tu disposes de **12 bois, 4 pierres et 8 vivres**. La bûche portée par Rémi est déjà affectée au foyer. Le feu possède 300 points de structure. S’il s’éteint, la partie est perdue, même lorsque tu es dans la mine.

1. **Récolte.** Place-toi près d’un pin. Quand les coins dorés l’encadrent, appuie sur X au clavier et attends la fin du travail. Marcher, frapper ou agir de nouveau interrompt le geste. Porte les trois bûches à l’auvent à gauche du feu. Le dépôt augmente le stock une seule fois. Si la réserve tombe, livre au foyer jusqu’à sa reconstruction.
2. **Construis.** Ouvre la roue et place l’emprise près du personnage. Le contour indique si l’emplacement convient, le seuil est doré. Un motif de refus apparaît si un accès est condamné. Rémi rejoint les travaux. Sur place, tu peux l’aider ou récupérer les matériaux non consommés en annulant.
3. **Choisis qui défend.** Dans **Roue → Habitants**, assigne un métier à chacun. Devant une tour vide et terminée, appuie sur X au clavier, choisis **Affecter un garde à cette tour** et sélectionne Silas. Il doit rejoindre son poste avant le premier tir. Le soir, **Cloche → Défendre les postes** mobilise le reste du village. Un résident mange une ration au crépuscule. La faim ralentit les travaux et les gardes.
4. **Tiens le sud.** Les directions des attaques sont annoncées au crépuscule. La nuit se termine après le dernier ennemi. Maintiens Z pour enchaîner les coups. Face à un adversaire au corps à corps, lève le bouclier juste avant l’impact pour l’étourdir. Sors du couloir rouge quand le chef charge, puis riposte. Les flèches en bord d’écran indiquent les ennemis hors du champ de vision. Si tu tombes, un voisin peut te secourir. Sinon, ta charge reste sur place et tu repars du foyer après un délai.

**Après une défaite**, choisis **Réessayer le jour** puis confirme pour repartir de l’aube en conservant les journées précédentes. En cas de victoire, le bilan annonce le prochain siège. Profite du matin pour réparer les brèches.

Les chiffres **dorés** indiquent les dégâts infligés aux pillards. Les chiffres **rouges** montrent les dégâts subis par ton personnage, les habitants ou les bâtiments. Les soins apparaissent en vert. Les effets réduits masquent ces chiffres.

| Raccourci | Plan | Bois | Pierre | Travail d’un bâtisseur nourri |
|---|---|---:|---:|---:|
| 1 | Palissade | 1 | 0 | 4 s par case |
| 2 | Porte | 3 | 0 | 8 s |
| 3 | Tour de guet | 6 | 4 | 22 s |
| 4 | Habitation | 9 | 2 | 24 s |
| 5 | Ferme | 6 | 2 | 18 s |
| 6 | Pont-levis | 8 | 4 | 22 s |

**Deux ouvertures éprouvées.** Pour couvrir le sud, place une tour un peu à droite du héros et six sections de palissade en travers du chemin, puis affecte Silas à la garde. Pour accueillir rapidement un survivant, construis une habitation et une porte, cherche le chariot au sud et escorte Maël jusqu’au feu. Une maison ajoute deux lits. Les personnes sans lit attendent au camp. Pour la deuxième stratégie, confie la cueillette à Maël, mobilise Alba et Silas pour la garde et sonne la cloche avant la nuit.

## Explorer le val

Choisis une expédition dans le **carnet de route** ou ouvre la **carte** avec G et marque l’une des huit destinations. Les points verts mènent au fanion. Si le passage est coupé, l’itinéraire s’arrête à la berge. Avec les conseils activés, les livraisons, les escortes et le retour au feu à la tombée de la nuit ont temporairement priorité sur ton repère.

- **Nord** — La carrière cache une galerie et un caveau gardé. Contourne le bloc central, descends, puis ouvre le coffre après le combat. Le maillet double les réparations. Le pic ouvre le coffre scellé près de la maison. Actionne le levier à droite du caveau, puis utilise-le de nouveau pour revenir près du camp.
- **Ouest** — L’abri des Pins est au nord-ouest. La hache d’acier divise par deux le temps de coupe manuelle.
- **Sud** — Les semences du chariot améliorent les récoltes de ferme. Le cueilleur s’occupe d’une ferme disponible. Sans ferme, il cherche des baies.
- **Est** — Répare le pont à l’endroit marqué par les planches. Accompagne Iris et Jo jusqu’au feu. Quand la route est ouverte à l’aube, un convoi apporte six bois à son arrivée. Le comptoir échange les rubis contre des vivres ou du matériel.

Avant de relever le tablier, vérifie le nombre de personnes isolées. Le treuil attend que le pont soit libre. Les créatures terrestres font un détour, les volantes traversent. Les ouvriers isolés attendent sur leur rive. Rouvre la route et sonne la cloche pour les faire revenir.

<details>
<summary>De la cinquième nuit au jour 30</summary>


Après la victoire courte, **Poursuivre** garde la carte, les dégâts, les stocks et les métiers. **Rejouer** propose la vallée initiale ou une autre graine. Une confirmation précède le remplacement de la colonie. Utilise un deuxième emplacement si tu veux garder ta première victoire intacte.

| Étape | Décision jouable |
|---|---|
| Jour 8 | Avec le maillet de la mine, construis la forge. Chaque amélioration coûte deux rubis. L’épée passe de 18 à 28 et les outils donnent une unité de plus par coupe ou extraction. |
| Jour 12 | Après le retour d’Iris, place le moulin en bord de rivière. La scierie ajoute deux bois ou la meule deux vivres par livraison de résident correspondante. Il est aussi possible de couper le débit. |
| Jour 15 | Repousse les deux chefs de siège pour recevoir le plan des fortifications. |
| Jour 20 | Construis remparts et bastion. La baliste du bastion couvre le front sans occuper de garde. |
| Jour 30 | À la trappe au nord du camp, décide qui t’accompagne et qui reste. Neutralise la garde, ferme les trois sceaux et préserve le foyer jusqu’à la fin du siège. |

</details>

## Sauvegardes et mise à jour

Le jeu sauvegarde ta colonie toutes les dix secondes de simulation, à l’aube, sur demande et en quittant normalement. **Sauvegarder et quitter vers le titre** te permet de changer d’emplacement. Les données du mod sont dans `saves/mods/TheLastSettlement/fileN.json`. Ferme Triforge et copie le dossier `saves` entier pour faire une sauvegarde externe.

Les raccourcis Mac utilisent `~/Library/Application Support/Triforge/Profiles/the-last-settlement-1-1/`. À la première installation, ils copient les emplacements ordinaires reconnus dans l’ancien profil `the-last-settlement`. Le profil 1.0 reste intact, avec ses états rapides. Pour commencer avec un profil vide, utilise `./Jouer.command --fresh` au tout premier lancement. Pour une installation manuelle, conserve une copie du profil avant la mise à jour. La [version 1.0.0](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.0.0) reste disponible. Dans les anciennes parties qui ont dépassé le premier jour, le nouveau point de reprise devient disponible à l’aube suivante.

## Développement

[L’archive source](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-sources.zip) rassemble les fichiers nécessaires à la compilation.

| Fichier | Rôle |
|---|---|
| [Content/equilibre.json](Content/equilibre.json) | Durées, coûts, capacités, rendements, dégâts et cinq premiers sièges |
| [Content/campagne.json](Content/campagne.json) | Chapitres et renforts des jours 6 à 30 |
| [Content/motifs.json](Content/motifs.json) et [Content/assemblages.json](Content/assemblages.json) | Références symboliques, couches et positions des composants |
| [TheLastSettlementMod.cs](TheLastSettlementMod.cs) | Intégration du moteur, sauvegardes, horloge et collisions |
| [Source/Colonie](Source/Colonie) | Simulation indépendante du rendu |
| [Source/Rendu](Source/Rendu) et [Source/Jeu](Source/Jeu) | Composition en mémoire, entrées, menus et présentation |
| [tests](tests) et [TESTS.md](TESTS.md) | Protocoles, résultats et limites |

Il faut le **SDK .NET 9** pour compiler. Installe le SDK dans le PATH et rends Triforge accessible. Dans ce projet, le modèle officiel reconnaît `/Applications/Triforge.app`. Le [carnet des essais](TESTS.md) donne les commandes du modèle et la procédure de publication.

```sh
./scripts/developper.sh tests
./scripts/developper.sh build
./scripts/developper.sh run
./scripts/developper.sh publier
python3 scripts/controler.py
```

Le fichier prêt à installer se trouve dans `dist/`. Après publication, le modèle garde aussi une copie dans `.triforge/Packages/`.

Le dossier privé `.triforge/` est créé pour le développement. Il ne fait partie ni de l’archive source ni du paquet. L’exécution de `scripts/identite.sh` régénère les deux illustrations de présentation à partir de [Frontispice.cs](Source/Rendu/Frontispice.cs). Le script [sons.py](scripts/sons.py) génère les 14 effets sonores courts. Les trois morceaux originaux et les cinq ambiances ont été créés avec OpenAI Sound puis mixés pour le jeu. Ils sont inclus au format Ogg Vorbis.
