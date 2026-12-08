# VOpt 3B : équivalence Oracle / SQL Server DEV pour `GetListMaterialMasterViewsByPlant`

- **Oracle :** DATAHUP, traité comme PROD. Lecture seule autorisée exceptionnellement (option 2).
- **SQL Server :** DEV uniquement (FRD1-SQL-D1, SAP-From-Snowflake). Un contrôle arrête la sonde si la cible n'est pas DEV.
- **Sonde :** hors dépôt, dans `%TEMP%\SapHupEquivProbe`. Les résultats agrégés sont dans `equiv.txt` et les exemples de numéros dans `exemples.txt`.

**Conclusion : MARC reste PARTIAL et c'est un NO-GO pour le VOpt 4.** SQL Server renvoie la valeur `ISQUALITYVIEW` à NULL là où Oracle renvoie « X » sur 171 lignes, ce qui change l'affichage de la vue Qualité. Il manque aussi des lignes côté SQL Server pour certaines usines.

La comparaison a tourné une seule fois, sans erreur ni relance.

**Accès Oracle effectués :**
- Uniquement des `SELECT`, via le `SapHupService` existant sur le contexte Oracle verrouillé.
- Délai maximal de 30 s par commande ; appels l'un après l'autre.
- Une requête bornée `FETCH FIRST 1000` pour l'échantillon (5,9 s).
- 565 numéros interrogés au total, par lots de 300 au plus.
- Aucun comptage global sur MARC.

Aucun numéro de matériau n'apparaît dans ce document.

## A. Vérifications préalables (étape 0)

**Environnement Oracle :**
- **Constaté :** `appsettings.json` ne déclare qu'une seule cible Oracle (`DATAHUP`), sans indication DEV, TEST ou PROD.
- **Décision de l'utilisateur :** la cible est traitée comme PROD, avec une lecture seule limitée autorisée.

**Historique git (constaté) :**

| Élément | Commit | Date |
|---|---|---|
| `SapHupServiceTests.cs` crée `new SapHupDbContext()` | `f8cb0d2` « Projets de test pour NET10 » | 2026-03-12 |
| Le verrou `SapHupDbContext_Security` lève une exception quand le contexte n'est pas configuré | `4a42f5f` « Externalisation des chaines de connexion dans appsettings.json » (#301) | 2026-09-02 |

Les 16 échecs de `SapHupServiceTests` existaient donc déjà avant le VOpt 3.

**Signatures (constaté) :** `ISapHupService` et `ISapHupSqlService` déclarent les mêmes méthodes, avec une `List<string>` en entrée et le même DTO `ListMaterialMasterViewsByPlantResult`.

## B. Tailles des 4 lots (constaté)

| Lot | Taille | Remarque |
|---|---:|---|
| 1. Tirage aléatoire dans SQL Server DEV | 300 | Aucun numéro en commun avec le lot 2 |
| 2. Échantillon Oracle (1000 premières lignes) | **145** | Les 1000 premières lignes ne contiennent que 145 matériaux distincts : chaque matériau a plusieurs usines |
| 3. Formes particulières | 50 | 10 de chaque : zéros en tête, alphanumériques, longueur 8, longueur 10, longueur 18 |
| 4. Numéros absents | 50 | Numéros générés, jamais trouvés de part et d'autre |

## C. Comparaison par lot (constaté)

| Lot | Lignes Oracle / SQL | Matériaux seulement côté Oracle | Couples communs | Couples absents de SQL | Couples absents d'Oracle | VIEWS différents | ISQUALITYVIEW « X » côté Oracle, NULL côté SQL |
|---|---|---:|---:|---:|---:|---:|---:|
| 1 | 2925 / 2747 | 0 | 2747 | 178 | 0 | 3 | 150 |
| 2 | 1003 / 809 | **58 / 145** | 809 | 194 | 0 | 0 | 9 |
| 3 | 424 / 404 | 0 | 404 | 20 | 0 | 1 | 12 |
| 4 | 0 / 0 | 0 | 0 | 0 | 0 | 0 | 0 |

Autres constats :
- **Doublons sur le couple (PART, PLANT) :** 0 de chaque côté.
- **Couples présents seulement dans SQL Server :** aucun.
- **Synchrone et asynchrone :** résultats identiques pour SQL Server (4 lots) et pour Oracle (contrôle sur 20 numéros).
- **Formes particulières (lot 3) :** les zéros en tête, les numéros alphanumériques et les longueurs 8, 10 et 18 sont tous trouvés de part et d'autre. Les numéros ont le même format dans les deux bases.

## D. Distributions de VIEWS et ISQUALITYVIEW (constaté)

| Lot | ISQUALITYVIEW Oracle | ISQUALITYVIEW SQL Server |
|---|---|---|
| 1 | Espace = 2162 ; X = 763 | NULL = 2134 ; X = 613 |
| 2 | Espace = 816 ; X = 187 | NULL = 664 ; X = 145 |
| 3 | Espace = 325 ; X = 99 | NULL = 317 ; X = 87 |

- Oracle stocke « pas de vue Qualité » sous forme d'**espace**, jamais NULL ni chaîne vide. SQL Server le stocke en **NULL**.
- **VIEWS :** les valeurs les plus fréquentes sont identiques (« D », « EDBGQ », « V », « LG »…). Les écarts de distribution viennent surtout des lignes absentes de SQL Server, par exemple la valeur « VEDLQBG » : 341 lignes côté Oracle contre 169 côté SQL Server dans le lot 1.

## E. Agrégats calculés sur les échantillons

Ces chiffres ne portent que sur les échantillons ; aucun comptage global n'a été fait.

- **Oracle :** 4352 lignes, 495 matériaux, 33 usines.
- **SQL Server :** 3960 lignes, 437 matériaux, 33 usines.

Usines avec un écart important :

| Usine | Lignes Oracle | Lignes SQL Server |
|---|---:|---:|
| **2191** | 246 | **1** |
| **2079** | 73 | 21 |
| **2099** | 41 | 11 |
| 2019 | 247 | 217 |
| 1012 | 77 | 67 |

La plupart des usines sont identiques ligne pour ligne (2011 à 2016, 2150, 2200, 2210, 2220…).

## F. Écarts classés

| Catégorie | Volume | Statut | Explication |
|---|---:|---|---|
| **a) Matériau présent d'un seul côté** | 58 matériaux (146 couples), tous dans le lot 2 et tous absents de SQL Server | Constaté | **Déduit :** ces matériaux viennent des 1000 premières lignes physiques de MARC, probablement d'anciens matériaux exclus de l'extraction Snowflake. **Non vérifié :** il faudrait le confirmer avec l'équipe Snowflake |
| **b) Usine présente d'un seul côté** | 246 couples, toujours absents de SQL Server | Constaté | **Déduit :** écart de périmètre d'extraction, concentré sur les usines 2191, 2079 et 2099. Ce n'est pas un simple décalage dans le temps, car certaines usines sont identiques et d'autres presque vides |
| **c) Valeur différente** | **175** : 171 lignes ISQUALITYVIEW « X » côté Oracle et NULL côté SQL Server, plus 4 VIEWS différents | Constaté | **Impact réel pour le consommateur** : avec le test `== "X"`, `IsQualityView` passe de `true` à `false` |
| **d) Espace côté Oracle, NULL côté SQL Server** | 2944 lignes | Constaté | Équivalent pour le consommateur (`== "X"` donne `false` des deux côtés) |
| **e) Autre** | 0 | Constaté | — |

**Exemples :**
- Pour la catégorie c, 29 exemples sont conservés hors dépôt, tous de la forme « X côté Oracle, NULL côté SQL Server ».
- Les 4 écarts de VIEWS ne figurent pas dans les exemples (limite de 10 par lot) : leur nature est **non vérifiée**.

**Hypothèse :** SQL Server DEV ne contient qu'une seule valeur non nulle pour cette colonne (VOpt 2E). La transformation Snowflake vers SQL Server convertit peut-être certains « X » en NULL, ou l'instantané est ancien. Ce point est **non vérifié**.

## G. Aucun fichier du dépôt modifié

Au moment de la sonde, `git status` du dépôt CommonLib était identique à celui de la fin du VOpt 3 :
- les 9 fichiers nouveaux non suivis du VOpt 3 ;
- `MCG.CommonLib.DataBaseAccess.Security.csproj` en `M`, déjà modifié avant le VOpt 3.

La sonde n'a créé ni modifié aucun fichier du dépôt. Ce rapport a été ajouté ensuite dans `Docs`, à la demande de l'utilisateur.

## H. Décision

**MARC reste PARTIAL.** Trois conditions sur les cinq ne sont pas remplies :

| Condition | Résultat |
|---|---|
| Aucun écart de catégorie c | Échec : 175 écarts, dont 171 avec un impact pour le consommateur |
| Aucun écart de catégorie e | Rempli : 0 écart |
| Écarts a et b expliqués | Échec : les causes ne sont que déduites, sans confirmation |
| Écarts a et b sous le seuil | Échec : 9,0 % des lignes Oracle (392 sur 4352) manquent côté SQL Server. Le seuil retenu est de 1 % au plus, ce qu'on pourrait attribuer à un simple décalage d'instantané |
| Catégorie d équivalente pour le consommateur | Rempli |

**NO-GO pour le VOpt 4.** Avant une nouvelle vérification, il faut :
1. **Avec l'équipe Snowflake :** expliquer pourquoi des « X » de QMATV deviennent NULL (transformation ou fraîcheur des données).
2. **Avec l'équipe Snowflake :** obtenir le périmètre d'extraction de MARC (usines 2191, 2079, 2099 ; matériaux anciens ou supprimés).
3. Relancer ensuite le VOpt 3B avec la même sonde, en ajoutant le détail des 4 écarts de VIEWS.

Le service SQL Server lui-même n'est pas en cause : son code se comporte comme le service Oracle (formats, casse, valeurs absentes, synchrone et asynchrone). Les écarts viennent des données chargées.
