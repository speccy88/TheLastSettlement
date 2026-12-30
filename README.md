![Le val de Saule à la tombée de la nuit](Package/banner.png)

# The Last Settlement

[**Télécharger le mod 1.0.0**](https://github.com/speccy88/TheLastSettlement/releases/download/v1.0.0/TheLastSettlement-1.0.0.tfmod) · [Toutes les versions](https://github.com/speccy88/TheLastSettlement/releases) · [English quick start](README.en.md)

**Garde la braise en vie pendant cinq nuits.** À l’aube, trois habitants t’attendent près d’une maison dont le toit a cédé. Les arbres que tu abats ne repoussent pas. Les murs que tu poses changent les trajets de tout le monde, y compris ceux des assaillants. Le village reste actif quand tu descends dans la mine.

Jeu solo en français pour **Triforge 1.10.1**, API 14.33. Compte environ 20 minutes pour le premier défi. Le parcours chronométré avec la tour a duré 19 min 49 s dans la vallée, plus les écrans de bilan et les chargements. Après la cinquième nuit, tu peux rejouer ou poursuivre la même colonie jusqu’au jour 30. Les deux victoires ont été obtenues dans Triforge avec des entrées automatisées. Le [carnet des essais](TESTS.md) décrit les conditions et les limites des mesures.

## Choisir son téléchargement

Il te faut **Triforge et ta propre copie originale d’*A Link to the Past***. La version américaine du jeu a servi aux essais. Les ressources du jeu de base restent sur ton ordinateur.

| Pour… | Fichier à choisir sur la [page de la version 1.0.0](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.0.0) |
|---|---|
| Jouer depuis le lanceur | `TheLastSettlement-1.0.0.tfmod` · [Installation du paquet](#installation-avec-le-paquet-seul) |
| Utiliser le raccourci Mac | `TheLastSettlement-1.0.0-complet.zip` · Décompresse toute l’archive avant d’ouvrir `Jouer.command`. |
| Étudier ou compiler le jeu | `TheLastSettlement-1.0.0-sources.zip` ou un clone du dépôt · Le paquet compilé est à télécharger séparément. |

## Jouer sur Mac avec le raccourci

- **Accès rapide** — Double-clique sur [Jouer.command](Jouer.command) dans le Finder. Le script ouvre la première colonie du profil **The Last Settlement**. Si elle est vide, il la crée. Ferme le jeu normalement pour enregistrer la dernière action.
- **Choix de la colonie** — Dans le lanceur Triforge, sélectionne le profil **The Last Settlement**, lance le jeu, puis appuie sur **Entrée** ou **Start**. Choisis un des trois emplacements. Tu peux aussi exécuter `./Jouer.command --choisir`.
- **Première prise en main** — Appuie sur **H**, ou ouvre **Start → Guide et commandes → Conseils du premier soir**. La partie reste en pause pendant la lecture.

Le raccourci emploie Python 3.9 ou plus récent et Triforge installés sur le Mac. Les fichiers du lanceur se trouvent dans `~/Library/Application Support/Triforge/Profiles/the-last-settlement/`. Le script crée uniquement ce profil. S’il trouve un dossier homonyme qu’il ne reconnaît pas, il s’arrête sans écrire dedans. Un emplacement d’une autre aventure est signalé comme protégé.

## Installation avec le paquet seul

1. Importe ta propre copie originale d’*A Link to the Past* dans le lanceur Triforge. La version américaine est celle vérifiée sur Mac.
2. Crée un **profil dédié** lié à cette copie, sans autre mod de campagne. Living World n’est pas requis.
3. Place `TheLastSettlement-1.0.0.tfmod` dans le dossier `Mods` de ce profil ou installe-le avec le lanceur. Laisse le paquet intact.
4. Lance le profil et choisis une colonie. Sur le MacBook Air M2, le réglage vérifié est une fenêtre 1 280 × 720, limite à 60 images/s, synchronisation verticale et lissage désactivés. La vue 1 280 × 800 est également prise en charge.

Le paquet fournit le code, les données de règles, les recettes d’assemblage, huit sons originaux, une icône et une bannière. Les graphismes du monde sont composés en mémoire à partir des ressources mises à disposition par le profil. La ROM, les planches de graphismes, les musiques du jeu de base et les sauvegardes restent hors du paquet. Si l’avertissement « motifs de substitution » s’affiche, vérifie la copie d’origine et la version de Triforge.

## Commandes

Les boutons ci-dessous suivent le profil Xbox par défaut de Triforge. Sur l’écran, un couple comme **X / B** désigne la touche clavier X et le bouton B de la manette. Avec une autre configuration, fie-toi aux indications fournies par Triforge.

| Action | Manette | Clavier | Souris |
|---|---|---|---|
| Marcher | Stick gauche ou croix | Flèches | Maintenir le clic gauche vers la destination |
| Agir ou confirmer | B | X | Clic sur une cible proche ou sur un choix |
| Changer de cible à proximité | Clic du stick droit, R3 | T | Molette |
| Frapper, maintenir pour enchaîner | A | Z | Clic droit maintenu |
| Garder le bouclier levé | LT ou X | A | Bouton central maintenu |
| Ouvrir ou fermer la roue | RT ou RB | C ou V | Bouton **Bâtir** |
| Choisir un plan, déplacer son empreinte | Stick puis croix | Flèches ou 1 à 6 | Clic dans la roue puis pointage |
| Tracer une enceinte | Maintenir B en déplaçant la croix | Maintenir X et une flèche | Glisser avec le clic gauche |
| Revenir, annuler la sélection | A | Z | Clic droit |
| Ouvrir le sac | Y ou Back | I ou S | Compteurs de ressources |
| Ouvrir le conseil | Start | Entrée | Bouton **Menu** |
| Suspendre le temps pour bâtir | Start → Planifier à l’arrêt | Espace | Menu → Planifier à l’arrêt |
| Reprendre après planification | Start | Espace | Fermer la roue puis Menu → Retour au val |
| Voir la carte | Start → Carte des expéditions | G | Menu → Carte des expéditions |
| Rappeler les ouvriers, défendre ou reprendre | Roue, diagonale haut-gauche | R | Panneau de l’heure ou **Cloche** |
| Faire venir le crépuscule | Cloche → Faire venir le crépuscule | N puis X | Confirmer dans la cloche |
| Sauvegarder | Start → Sauvegarder | K | Menu → Sauvegarder |
| Ateliers de campagne | X dans la roue ou Start → Ateliers et fortifications | A dans la roue | Bouton des ateliers |

La roue ralentit la simulation à un cinquième de sa vitesse. Le conseil, les fiches et le sac la suspendent. Le saut au crépuscule ne fabrique aucune ressource. Dans **Réglage des sons**, ajuste séparément les actions et les alertes de 0 à 3.

## Premier jour

Tu disposes de **12 bois, 4 pierres et 8 vivres**. La bûche portée par Rémi est déjà affectée au foyer. Le feu possède 300 points de structure. S’il s’éteint, la partie est perdue, même lorsque tu es dans la mine.

1. **Récolte.** Place-toi près d’un pin. Quand les coins dorés l’encadrent, appuie sur X au clavier et attends la fin du travail. Marcher, frapper ou agir de nouveau interrompt le geste. Porte les trois bûches à l’auvent à gauche du feu. Le dépôt augmente le stock une seule fois. Si la réserve tombe, livre au foyer jusqu’à sa reconstruction.
2. **Construis.** Ouvre la roue et place l’emprise près du personnage. Le contour indique si l’emplacement convient, le seuil est doré. Un motif de refus apparaît si un accès est condamné. Rémi rejoint les travaux. Sur place, tu peux l’aider ou récupérer les matériaux non consommés en annulant.
3. **Choisis qui défend.** Dans **Roue → Habitants**, assigne un métier à chacun. Un archer doit rejoindre la tour avant le premier tir. Le soir, **Cloche → Défendre les postes** mobilise le reste du village. Un résident mange une ration au crépuscule. La faim ralentit les travaux et les gardes.
4. **Tiens le sud.** Les directions des attaques sont annoncées au crépuscule. La nuit se termine après le dernier ennemi. Une charge est signalée par un trait et un cadre au sol. Esquive, puis frappe pendant l’étourdissement. Si tu tombes, un voisin peut te secourir. Sinon, ta charge reste sur place et tu repars du foyer après un délai.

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

- **Nord** — La carrière cache une galerie et un caveau gardé. Contourne le bloc central, descends, puis ouvre le coffre après le combat. Le maillet double les réparations. Le pic ouvre le coffre scellé près de la maison. Actionne le levier à droite du caveau, puis utilise-le de nouveau pour revenir près du camp.
- **Ouest** — L’abri des Pins est au nord-ouest. La hache d’acier divise par deux le temps de coupe manuelle.
- **Sud** — Les semences du chariot améliorent les récoltes de ferme. Le cueilleur s’occupe d’une ferme disponible. Sans ferme, il cherche des baies.
- **Est** — Répare le pont à l’endroit marqué par les planches. Accompagne Iris et Jo jusqu’au feu. Quand la route est ouverte à l’aube, un convoi apporte six bois à son arrivée. Le comptoir échange les rubis contre des vivres ou du matériel.

Avant de relever le tablier, vérifie le nombre de personnes isolées. Le treuil attend que le pont soit libre. Les créatures terrestres font un détour, les volantes traversent. Les ouvriers isolés attendent sur leur rive. Rouvre la route et sonne la cloche pour les faire revenir.

## De la cinquième nuit au jour 30

Après la victoire courte, **Poursuivre** garde la carte, les dégâts, les stocks et les métiers. **Rejouer** propose la vallée initiale ou une autre graine. Une confirmation précède le remplacement de la colonie. Utilise un deuxième emplacement si tu veux garder ta première victoire intacte.

| Étape | Décision jouable |
|---|---|
| Jour 8 | Avec le maillet de la mine, construis la forge. Chaque amélioration coûte deux rubis. L’épée passe de 18 à 28 et les outils donnent une unité de plus par coupe ou extraction. |
| Jour 12 | Après le retour d’Iris, place le moulin en bord de rivière. La scierie ajoute deux bois ou la meule deux vivres par livraison de résident correspondante. Il est aussi possible de couper le débit. |
| Jour 15 | Repousse les deux chefs de siège pour recevoir le plan des fortifications. |
| Jour 20 | Construis remparts et bastion. La baliste du bastion couvre le front sans occuper de garde. |
| Jour 30 | À la trappe au nord du camp, décide qui t’accompagne et qui reste. Neutralise la garde, ferme les trois sceaux et préserve le foyer jusqu’à la fin du siège. |

## Sauvegardes et développement

Le jeu sauvegarde les données de la colonie toutes les dix secondes de simulation, à l’aube, à la reprise, sur demande et en quittant normalement. Le fichier versionné est conservé par Triforge dans le profil, sous `saves/mods/TheLastSettlement/fileN.json`. Pour sauvegarder une partie en dehors du jeu, copie le dossier `saves` complet une fois Triforge fermé. Les états rapides de Triforge sont aussi pris en charge.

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

Le dossier privé `.triforge/` est créé pour le développement. Il ne fait partie ni de l’archive source ni du paquet. L’exécution de `scripts/identite.sh` régénère les deux illustrations de présentation à partir de [Frontispice.cs](Source/Rendu/Frontispice.cs). Le script [sons.py](scripts/sons.py) génère les effets sonores locaux.
