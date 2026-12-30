# The Last Settlement · carnet des essais

Édition locale 1.0.0, sur MacBook Air M2 avec 16 Go de mémoire. Le fichier [resultats.json](tests/resultats.json) permet de rapprocher les mesures du paquet sans distribuer les profils, les sauvegardes ni les captures du jeu.

**Bilan de validation** — 31 tests de simulation réussis, 28 scénarios d’intégration réussis. Les scénarios du moteur incluent deux victoires à la nuit 5 et deux victoires de campagne. Les vérifications du lanceur, de l’audio et de la reconstruction sont comptées séparément.

## Environnement vérifié

| Composant | Version ou réglage |
|---|---|
| Système | macOS 27.2.1, 26B131, arm64 |
| Moteur | Triforge.app 1.10.1, API 14.33 |
| Compilation | SDK .NET 9.0.321, cible net9.0, publication optimisée |
| Ressources | Copie originale USA déjà importée dans le lanceur. Aucun autre mod actif |
| Outils d’essai | Python 3.13, ImageMagick 7.1.2-21. Le raccourci a aussi été essayé avec Python 3.9.6 |
| Affichage | Fenêtre 1 280 × 720 ou 1 280 × 800, limite à 60, synchronisation verticale et lissage désactivés |

Le projet utilise le modèle C# officiel. Dans la copie du script de préparation pour macOS, la recherche de données ignore les profils modifiés afin de pouvoir développer même si un autre projet est sélectionné dans le lanceur. L’installation originale et les autres profils restent séparés du dossier de travail. La commande `./Jouer.command --tester` exerce directement l’exécutable installé dans Applications avec une nouvelle colonie temporaire, puis le ferme et le relance pour contrôler la reprise.

## Reproduire les essais

Décompresser l’archive dans un répertoire de travail. L’archive source seule nécessite une publication avant les essais du paquet. Pour les seules simulations, le SDK .NET 9 suffit. Sur le Mac de développement, le SDK est déjà disponible via le script de projet. Pour utiliser directement les commandes `dotnet` dans un terminal, si nécessaire, préparer le PATH comme ci-dessous.

```sh
if [ -x "$PWD/.triforge/dotnet/dotnet" ]; then
  export DOTNET_ROOT="$PWD/.triforge/dotnet"
  export PATH="$DOTNET_ROOT:$PATH"
fi
export DOTNET_CLI_HOME="$PWD/.triforge/home"
export DOTNET_NOLOGO=1 DOTNET_CLI_TELEMETRY_OPTOUT=1
dotnet run -c Release --project tests/Simulation.csproj
dotnet build
./scripts/developper.sh cli
dotnet publish -p:PublishProfile=Triforge
python3 scripts/controler.py .triforge/Packages/TheLastSettlement-1.0.0.tfmod
```

Le mode `cli` exécute `dotnet build` puis `dotnet run --no-build --no-launch-profile -- …` avec le profil provisoire et les paramètres de capture décrits dans [cli.py](tests/cli.py). Il vérifie la création d’une sauvegarde et le rendu au rappel 480. Pour jouer sans limite de durée dans un profil de développement, utiliser `./scripts/developper.sh run`. La commande `./scripts/developper.sh publier` effectue la publication, le contrôle et la copie dans `dist/`.

Avec Triforge, Python et ImageMagick disponibles, effectuer ensuite les essais suivants depuis la racine du projet. Chaque série emploie de nouveaux dossiers pour éviter de réutiliser une partie par erreur. Ne pas activer l’option `-O` de Python, qui désactive les assertions.

```sh
python3 -B scripts/controler.py
./Jouer.command --tester
serie="val$(date +%Y%m%d-%H%M%S)"
paquet="dist/TheLastSettlement-1.0.0.tfmod"
python3 -B tests/verifier.py "$serie"
python3 -B tests/performance.py "$serie-bis-" "$paquet"
python3 -B tests/affichage.py "$serie" "$paquet"
python3 -B tests/duree.py "$serie-chrono" "$paquet" --live
python3 -B tests/bilan.py "$serie" --chrono "$serie-chrono" --bis "$serie-bis-" --sortie tests/resultats.json
```

Les résultats du jeu se trouvent sous `.triforge/runs/`, les journaux du pilote sous `.triforge/validation/`. Les essais occupent temporairement de l’espace pour leurs propres profils et captures. [bilan.py](tests/bilan.py) rapproche les copies du paquet des empreintes enregistrées, vérifie les 6 passages de la palissade du sol à l’obstacle puis au sol et compare le bilan du parcours chronométré à celui du parcours rapide.

Pour rejouer précisément une fermeture au jour 4, remplacer la commande de chronométrage et celle d’agrégation par le bloc suivant. Le pilote lit l’heure et la fraction de pas restantes pour recaler les commandes. Il ne modifie pas les données de la partie. On peut également enlever `--live` aux deux premières lignes pour un contrôle rapide de la reprise sans mesure de cadence. Dans ce cas, omettre la troisième ligne, qui exige des mesures en temps réel.

```sh
python3 -B tests/duree.py "$serie-debut" "$paquet" --pause-jour4 --live
python3 -B tests/duree.py "$serie-fin" "$paquet" --reprendre "$serie-debut" --live
python3 -B tests/bilan.py "$serie" --chrono "$serie-debut" --reprise "$serie-fin" --bis "$serie-bis-" --sortie tests/resultats.json
```

## Déroulement de la validation

1. **Clairière.** La berge, les silhouettes, la maison et la première clôture ont été examinées dans le moteur. La même clairière sert de point de départ au jeu. Le premier jalon de cinq nuits a ensuite été publié localement et gagné dans Triforge avant l’extension de la campagne.
2. **Simulation.** Les tests C# de [Simulation.cs](tests/Simulation.cs), [Campagne.cs](tests/Campagne.cs), [Robustesse.cs](tests/Robustesse.cs) et [Passages.cs](tests/Passages.cs) appellent directement la logique du village. Certains cas ciblés placent un personnage ou fixent des stocks et un jour pour isoler une règle. Ils vérifient notamment les accès sur 48 graines, les approvisionnements, la faim, la réparation, le tir, la création d’une brèche et les conditions de fin.
3. **Parcours natifs.** [native.py](tests/native.py) demande à l’exécutable de Triforge d’installer le `.tfmod` dans des profils vierges. Les essais envoient des entrées clavier, souris ou manette par les options du moteur. Un parcours repris copie seulement le répertoire de sauvegarde issu du parcours précédent. Aucune sauvegarde n’est éditée pour vaincre un siège, passer un jour ou obtenir des matériaux. En mode rapide, tous les pas sont calculés. Seules certaines images sont dessinées. Les mesures de cadence et le chronométrage complet utilisent le mode normal.
4. **Observation visuelle.** Les captures ont été relues localement. Le contrôle porte sur l’accueil et les emplacements, l’aube, les travaux, les fins de journée, la lumière de nuit, le siège, les deux salles de la mine, le treuil, la carte, les menus, la source et les bilans. La manette est virtuelle. La prise en main sur une manette physique et ses gâchettes analogiques reste à confirmer.

## Terrain et ressources

La vallée est un monde indépendant de 2 × 2 cellules de 512 pixels, soit 64 × 64 cases. La carte extérieure, les accès et les salles sont définis dans le projet. Les comportements de collision de Triforge sont synchronisés par le registre de tuiles. Une case de jeu est composée de quatre sous-tuiles de huit pixels. Le journal de la cinquième nuit permet notamment de contrôler le retour à `Floor/Floor/Floor/Floor` des cases précédemment marquées `Solid/Solid/Solid/Solid`. Les personnages, projectiles et chemins consultent la même occupation logique.

Les noms de zones, personnes, objets et créatures proviennent des énumérations de l’API. Les nombres de [motifs.json](Content/motifs.json) désignent des coordonnées de motifs ou les palettes et les cadres demandés à `Pictures.Frame`. Le rendu utilise les images fournies par le profil après ouverture du monde. Les recettes de [assemblages.json](Content/assemblages.json) indiquent les positions relatives et les couches. Les dimensions au sol sont dans [equilibre.json](Content/equilibre.json). Les compléments animés et les états du bâtiment sont dessinés par le projet. Le contrôle du profil USA relève **132 motifs en mémoire et zéro substitution**. Ce nombre comprend les compositions et les variantes en cache.

La colonie simule elle-même les escortes, les rôles, les chemins et les renforts, y compris quand le personnage entre dans une autre salle. Les commandes natives de compagnon et les vagues limitées à une salle ne pilotent pas ces unités. L’horloge utilise 30 pas par seconde de jeu pour 60 mises à jour du moteur et une interpolation visuelle. Elle ne modifie ni `Game.Time` ni `Game.Weather`. La génération initiale utilise la graine 731. Les variantes demandent une graine à `Game.Random` et la conservent dans la sauvegarde.

## Parties terminées dans le moteur

Les quatre lignes correspondent à des victoires obtenues par des commandes automatisées dans Triforge. Un pas dure 1/30 de seconde dans le val. Les écrans de bilan suspendent le temps, la roue et le placement le ralentissent. Les valeurs ci-dessous excluent donc les pauses.

| Partie | Progression | Pas de simulation | Éliminations | Structure finale du foyer |
|---|---|---:|---:|---:|
| [Tour et six palissades](tests/parcours.py) | Départ en 16:10, chef de la nuit 5 vaincu | 35 663 | 33 | 222 / 300 |
| [Habitation et porte](tests/habitation.py) | Maël ramené le premier jour, reprise à la première aube et victoire à la cinquième | 34 932 | 33 | 291 / 300 |
| [Campagne continue](tests/parcours.py) | Départ en 16:9, victoire courte, poursuite, trois sceaux et dernier siège au jour 30 | 216 800 | 298 | 195 / 300 |
| [Campagne avec ateliers](tests/ateliers.py) | Reprise de la victoire courte avec la tour, développement puis victoire au jour 30 | 214 692 | 300 | 176 / 300 |

**Première ouverture.** L’ordre de construction engage les 12 bois et les 4 pierres. Silas prend son poste après l’achèvement de la tour. Le foyer termine les cinq sièges à 300, 300, 282, 300 puis 222. Le jeu compte successivement 4, 5, 7, 8 et 9 ennemis vaincus. Les réparations de jour expliquent le retour à 300 avant la quatrième aube. Les ennemis ont ouvert des brèches dans les palissades.

**Deuxième ouverture.** L’habitation et la porte engagent 12 bois et 2 pierres. L’escorte de Maël porte le nombre de résidents à quatre. Les quatre habitants ont mangé le premier soir et le dernier soir. Deux gardes au sol et le personnage ont défendu le village sans tour. Ces deux essais portent sur la graine initiale et ne suffisent pas à classer les deux stratégies sur toutes les cartes.

**Campagne.** Sur le parcours avec ateliers, le personnage a rapporté le maillet et le pic, utilisé le raccourci du caveau, ouvert le secret de l’ambre et secouru la famille. La forge a permis la trempe de l’épée, de 18 à 28 dégâts, ainsi que l’amélioration des outils. Le moulin a ajouté 128 unités et les 23 convois ont livré 138 bois. Le plan de pierre obtenu après le siège du jour 15 a servi à bâtir un rempart et le bastion. La baliste autonome a un test C# dédié. Au jour 30, Alba a accompagné le personnage, les autres résidents ont gardé le village. Le dernier bilan confirme trois sceaux désactivés et la survie du foyer. Le contrôle C# du dernier siège sans fermeture de la source refuse la victoire.

## Contrôles ciblés

| Sujet | Observation |
|---|---|
| Coupe, charge et reprise | Trois bois portés, 12 en réserve. Après relance et dépôt, 15 bois, une livraison et une souche. Le contrôle de l’état rapide avec Maj + F1 puis F1 revient aussi à 15 bois après avoir rejoué la livraison. |
| Chantier | Une réservation est débitée une fois. Les tests couvrent l’annulation d’un projet intact, à mi-parcours et après une destruction. |
| Tour et garde | Une tour vide reste silencieuse. Une fois l’archer arrivé, les tirs passent au-dessus de son poste. Un mur opaque entre la cible et l’archer coupe la ligne de tir. |
| Mine en plein siège | De 5 777 à 6 377 pas, 20 secondes se sont écoulées. Le même ennemi 9 est passé de (472, 996) à (472, 536) avec ses 47 points. Le troisième groupe est arrivé et le foyer est passé de 300 à 250. Une seconde entrée 100 pas plus tôt aboutit à 270. |
| Reprise au milieu d’une vague | Sauvegarde au pas 6 040 après deux groupes sur quatre, un ennemi actif. Le nouvel exécutable retrouve les positions, cibles, réservations, horloge et phase. Les deux seuls groupes restants apparaissent et l’aube compte quatre éliminations. |
| Intégrité de reprise | [excursions.py](tests/excursions.py) compare l’empreinte de la totalité de l’état sérialisé et la fraction de pas à la fermeture puis à la réouverture. Une version de sauvegarde inconnue est refusée. |
| Pont et nouvelles constructions | Le levage attend que les pieds quittent le tablier. Un convoi bloqué retrouve sa route. Un attaquant isolé à l’est garde son identité, peut percer une enceinte et réapparaît au sud après son trajet. Une aile traverse directement. |
| Protection des passages | Un buisson ne repousse pas sur le seuil d’une tour. Un retour après une chute évite une porte fermée. Jo et le convoi peuvent quitter le hameau si leur emplacement initial est bâti. |
| Défaite et reprise | En l’absence du personnage, le feu a atteint zéro dès la première nuit. Après confirmation du redémarrage, le foyer revient à 300, sans groupe en cours. |
| Écrans et entrées | Curseur dans les quatre cellules aux deux formats. Retour de l’inventaire et du conseil sans coup ni déplacement. Départ depuis le titre, création du deuxième emplacement et relance sans création parasite du premier. |
| Clavier et souris | Guide, carte, cloche, pause de construction, sauvegarde, crépuscule anticipé. Sélection et pose d’une tour, marche au clic sur une case libre proche, attaque, puis ouverture et fermeture du sac. |
| Manette | Le pilote virtuel du moteur exerce RB, le stick, la croix, la confirmation, le retour, l’inventaire, la parade, Start et le coup d’épée. Les noms de commande R2 et L2 sont reconnus comme RT et LT par `ControlInput.OfController`. L’essai virtuel ne reproduit pas la course des gâchettes. |
| Sons | [options.py](tests/options.py) règle actions et alertes à 0 et 1, relance le jeu puis passe à 2 et 1. Les paramètres sont conservés indépendamment. Ce test active le moteur audio, sans mesure acoustique des haut-parleurs. |

Les essais complémentaires se lancent avec `python3 -B tests/options.py "$serie-son-" "$paquet"` et `python3 -B tests/profil.py`. Le second utilise un répertoire temporaire. Il contrôle le refus d’un dossier homonyme, d’un lien symbolique, d’un autre mod et d’une installation modifiée. Une installation répétée doit préserver les réglages modifiés et le témoin de sauvegarde.

## Les cinq nuits à vitesse normale

Pendant le parcours chronométré avec la tour, la fenêtre a été fermée proprement au jour 4, au pas 25 712, dix secondes avant le crépuscule. Le pilote de capture attendait des images ultérieures et s’est arrêté avec une erreur d’incomplétude. Triforge avait quitté avec le code 0 et écrit son état. Une seconde exécution a repris la sauvegarde telle quelle. La fraction de pas et l’empreinte de l’état chargé correspondaient au dernier enregistrement. Les deux étapes ont utilisé le même paquet à vitesse normale, sans saut au crépuscule.

La victoire a demandé **19 min 49 s de simulation** (35 663 pas). Le chronomètre extérieur relève **20 min 19,5 s** en cumulant les deux processus de jeu, lancements, chargements et bilans compris. Le premier a tourné 878,014 secondes, le second 341,481. La période de fermeture et les contrôles entre les deux exécutions sont exclus. Le bilan de la cinquième nuit, la fraction de pas et l’empreinte de la totalité de l’état final coïncident avec le parcours natif ininterrompu.

## Cadence sur le M2

Le compteur mesure les appels de rendu reçus par le mod par seconde de temps réel, indépendamment du nombre de pas simulés. Il ne mesure pas directement la sortie de l’écran. Le relevé porte sur deux essais par situation, réalisés avec le même paquet en 1 280 × 720, limite à 60, audio coupé pour les mesures, sans lissage ni synchronisation verticale. Le pilote autorise les entrées en arrière-plan dans ses propres profils. Les autres logiciels du Mac sont restés actifs.

[performance.py](tests/performance.py) prépare le milieu de la nuit 5 avec trois ennemis actifs après deux groupes sur trois. Le jour 1 est mesuré dans la clairière de départ. Chacun des deux essais repart dans un nouveau processus à vitesse normale. La première série de 300 mises à jour est écartée pour la mise en route. Les quatre séries suivantes comptent ensemble pour environ 20 secondes.

| Situation | Dessins | Temps mesuré | Dessins / s | Calcul du mod / mise à jour | Dessin du mod / image |
|---|---:|---:|---:|---:|---:|
| Jour 1, essai 1 | 1 200 | 20,016 s | 59,95 | 0,019 ms | 1,914 ms |
| Nuit 5, essai 1 | 664 | 20,011 s | 33,18 | 0,029 ms | 2,183 ms |
| Jour 1, essai 2 | 1 199 | 20,021 s | 59,89 | 0,019 ms | 1,883 ms |
| Nuit 5, essai 2 | 1 199 | 20,002 s | 59,94 | 0,021 ms | 2,119 ms |

La baisse constatée sur le premier siège était réelle. La cause exacte reste indéterminée. Les durées de calcul et de dessin ci-dessus couvrent le travail du mod, sans le reste du moteur ni la présentation GPU. Le temps de simulation s’est bien écoulé pendant la baisse et le même siège s’est déroulé de façon identique. Ces résultats ne garantissent pas 60 images/s en continu.

### Partie chronométrée complète

Les 241 fenêtres complètes de 300 mises à jour couvrent 1 206,306 secondes sur les deux lancements. Le démarrage du jeu et les fractions de fenêtre en fin de processus ne donnent pas de fenêtre de mesure complète. Les phases sont classées selon la dernière mise à jour de chaque fenêtre, y compris les bilans. Le son est désactivé dans ce test.

| Observation | Durée des relevés | Dessins | Dessins / s |
|---|---:|---:|---:|
| Premier lancement, jusqu’au jour 4 | 870,984 s | 30 240 | 34,72 |
| Reprise, nuits 4 et 5 | 335,322 s | 20 040 | 59,76 |
| Ensemble | 1 206,306 s | 50 280 | **41,68** |

Sur les 241 fenêtres, 154 sont sous 35 dessins/s et 81 atteignent au moins 58. La baisse est aussi visible de jour. Le coût moyen mesuré du dessin du mod est de 2,260 ms. La simulation garde le même résultat malgré ces écarts.

### Comparaison des paramètres d’affichage

[affichage.py](tests/affichage.py) a rejoué la même séquence du siège 5 dans quatre processus. Le pilote compare le point de départ, les trois sauvegardes automatiques prises pendant la mesure et l’état à l’ouverture du conseil. Une pause a été ajoutée après la mesure car la fermeture après capture pouvait intervenir une mise à jour plus tard selon la cadence. Les quatre essais se terminent maintenant au même pas 35 475, avec la même fraction de pas et la même empreinte.

| Ordre de passage | Fenêtre | Limite demandée | Dessins / s |
|---|---|---:|---:|
| A | 1 280 × 720 | 60 | 59,61 |
| B | 1 280 × 720 | 120 | 119,08 |
| C | 800 × 450 | 60 | 59,79 |
| D | 1 280 × 720 | 60 | 59,73 |

Le passage à 120 augmente le nombre d’appels de rendu. Les positions sont toujours interpolées à partir des 30 pas de simulation et des 60 mises à jour du moteur. Les images comparées aux mêmes instants sur A et B sont identiques pixel par pixel. Ces essais courts n’ont pas reproduit la baisse durable du premier lancement. La petite fenêtre n’a pas apporté de gain significatif. Le profil conserve donc la résolution de 1 280 × 720 et la limite à 60.

## Installation, publication et limites

Le SDK a compilé le projet sans erreur ni avertissement de compilation. La publication a produit le fichier `TheLastSettlement-1.0.0.tfmod`. L’outil de catalogue `TFPACK` émet trois avertissements concernant les captures, le site et la licence. La [version GitHub](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.0.0) distribue ce même paquet, sans les captures des essais. Aucune licence de redistribution n’a été choisie. Aucune soumission au catalogue n’a été faite.

Au démarrage de l’exécutable installé, le pilote graphique de macOS a signalé une fois par processus une texture OpenGL indisponible (`GLD_TEXTURE_INDEX_2D`). La scène, les animations observées et les contrôles de chargement des motifs sont corrects sur cette machine. D’autres versions du moteur, des ressources régionales et d’autres machines n’ont pas été évaluées.

Le lanceur a installé le paquet dans son propre profil, puis vérifié les mêmes fichiers lors d’une deuxième exécution. Les six fichiers `profile.json` existants avaient les mêmes empreintes avant et après. Les parties d’essai ont été effectuées dans des profils temporaires. Les trois emplacements de jeu destinés au joueur étaient libres à la livraison.

[controler.py](scripts/controler.py) contrôle l’archive ZIP interne, son manifeste et les empreintes des 16 fichiers autorisés. Le contenu se limite à la DLL optimisée, ses symboles de débogage sans chemins locaux du poste, quatre fichiers JSON, huit effets WAV mono d’origine et deux illustrations créées pour ce projet. Les archives de distribution n’embarquent ni ROM, ni données graphiques extraites, ni musique, ni autre projet, ni profil, ni sauvegarde, ni dossier privé `.triforge/`. Le SDK et l’exécutable de Triforge restent locaux.

Pour contrôler la reconstruction, les deux archives ont été décompressées dans des répertoires neufs. Les fichiers de lancement ont conservé leurs droits d’exécution. Dans la copie issue de l’archive source, la compilation et les 31 tests C# ont réussi. La publication a produit les 16 mêmes fichiers au bit près, DLL et symboles compris. Les illustrations et effets régénérés indépendamment à partir des scripts ont également passé le contrôle du paquet d’origine.

Pour régénérer les archives, une fois le paquet et le bilan prêts, exécuter les commandes ci-dessous. Une nouvelle publication peut avoir une date différente dans `mod.json` et donc une empreinte globale différente.

```sh
python3 -B scripts/distribuer.py
(cd dist && shasum -a 256 -c SHA256SUMS.txt)
```

## Références de développement

Le modèle et les commentaires XML installés avec Triforge 1.10.1 servent de référence pour les signatures du moteur. Les liens de lecture associés sont le [guide de démarrage](https://lejiww.github.io/triforge/mod/getting-started.html), [Small Quest](https://lejiww.github.io/triforge/mod/a-complete-game.html), [la présentation d’architecture de Hyrule Below](https://github.com/rages4calm/Triforge-Hyrule-Below/blob/main/ARCHITECTURE.md), [les règles de distribution](https://lejiww.github.io/triforge/mod/rules-and-limits.html), [les graphismes](https://lejiww.github.io/triforge/mod/graphics.html), [ModWorld](https://lejiww.github.io/triforge/api/ModWorld.html), [TileRegistry](https://lejiww.github.io/triforge/api/TileRegistry.html), [les compagnons](https://lejiww.github.io/triforge/mod/companions.html), [les vagues](https://lejiww.github.io/triforge/mod/waves-and-room-types.html), [les entrées](https://lejiww.github.io/triforge/mod/screens-and-menus.html) et [la persistance](https://lejiww.github.io/triforge/mod/how-a-mod-works.html).
