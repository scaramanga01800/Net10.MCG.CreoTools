# VOpt 2C : validation du mapping Vendor sur SQL Server DEV

| Élément | Valeur |
|---|---|
| Mode | Lecture seule / validation runtime |
| Projet | MCG.CommonLib.DataBaseAccess |
| Méthodes | `SearchVendors`, `SearchVendorsAsync`, `GetSearchVendorFromNumber`, `GetSearchVendorFromNumberAsync` |
| Base | `SAP-From-Snowflake` sur `FRD1-SQL-D1` (DEV) |
| Tables contrôlées | `dbo.DT_SAP_VENDOR`, `dbo.DT_SAP_VENDOR_TO_COMPANY_CODE` |
| Rapports précédents | VOpt 1, VOpt 2, VOpt 2B (dossier `Docs`) |

## Synthèse

- La table `dbo.DT_SAP_VENDOR` est **vide** en DEV (0 ligne).
- Les correspondances LFA1 ne peuvent pas être validées sur des données réelles, et les quatre méthodes Vendor renverraient des résultats vides.
- La table `DT_SAP_VENDOR_TO_COMPANY_CODE` est alimentée et propre.
- Décision : **NO-GO** (partie H).

**Conditions d'exécution :**
- Aucun fichier source n'a été modifié. Aucun accès à Oracle ni à PROD.
- Sonde temporaire hors dépôt (`%TEMP%\SapHupVendorProbe`), utilisant le mécanisme de connexion du VOpt 2A, sans affichage de secret.
- Requêtes exclusivement `SELECT` agrégées, en lecture seule (`ApplicationIntent=ReadOnly`), limitées aux deux tables autorisées. Aucun nom ni identifiant individuel n'a été affiché.

## A. Résultats des contrôles

| Contrôle | DT_SAP_VENDOR | DT_SAP_VENDOR_TO_COMPANY_CODE |
|---|---|---|
| Nombre de lignes | **0** | 32 845 |
| Fournisseurs distincts | 0 | 29 765 |
| Sociétés (COMPANY_CODE) distinctes | sans objet | 50 |
| Requêtes en erreur | aucune | aucune |

## B. Validation des 7 correspondances

Types Oracle relus dans `SapHupDbContext` (`IsUnicode(false)`) ; types SQL Server lus dans `sys.columns`. Les longueurs SQL Server sont exprimées en caractères (`max_length` divisé par 2 en `nvarchar`).

| Correspondance | Oracle | SQL Server | Nullabilité SQL Server | Compatibilité technique | Validation sur données |
|---|---|---|---|---|---|
| LFA1.LIFNR → SUPPLIER | varchar 10, clé primaire | nvarchar(10) | NULL autorisé | ✅ | ❌ table vide |
| LFA1.NAME1 → NAME_1 | varchar 35 | nvarchar(35) | NULL autorisé | ✅ | ❌ table vide |
| LFA1.LAND1 → COUNTRY | varchar 3 | nvarchar(3) | NULL autorisé | ✅ | ❌ table vide |
| LFA1.ORT01 → CITY | varchar 35 | nvarchar(35) | NULL autorisé | ✅ | ❌ table vide |
| LFA1.LOEVM → CENTRAL_DELETION_FLAG | varchar 1 | nvarchar(1) | NULL autorisé | ✅ | ❌ table vide |
| LFB1.LIFNR → ACCOUNT_NUMBER_OF_SUPPLIER | varchar 10, clé (LIFNR, BUKRS) | nvarchar(10) | NULL autorisé, aucun NULL constaté | ✅ | ✅ format cohérent |
| LFB1.BUKRS → COMPANY_CODE | varchar 4 | nvarchar(4) | NULL autorisé, aucun NULL constaté | ✅ | ✅ format cohérent |

- **Compatibilité avec le DTO :** toutes les propriétés de `VendorSearchResult` (LIFNR, NAME1, LAND1, BUKRS, ORT01) sont des `string?`. Elles acceptent les colonnes `nvarchar` nullables sans conversion.
- **Validation métier :** les 7 correspondances sont techniquement compatibles et cohérentes avec le dictionnaire SAP. Seules les 2 colonnes LFB1 sont validées sur données ; les 5 colonnes LFA1 restent **CANDIDAT**.

## C. Contrôle des identifiants

| Indicateur | ACCOUNT_NUMBER_OF_SUPPLIER | COMPANY_CODE |
|---|---|---|
| NULL | 0 | 0 |
| Chaînes vides | 0 | 0 |
| Espaces en début ou fin | 0 | 0 |
| Minuscules | 0 | 0 |
| Valeurs entièrement numériques | 31 416 | 26 598 |
| Numériques de 10 caractères avec zéros en tête | **31 416 (100 % des numériques)** | sans objet |
| Numériques de moins de 10 caractères (zéros supprimés) | **0** | sans objet |
| Valeurs alphanumériques | 1 429 (longueur 5 ou 6) | 6 247 |
| Longueur min / max | 5 / 10 | 4 / 4 |

Répartition des longueurs de ACCOUNT_NUMBER_OF_SUPPLIER : 14 valeurs de 5 caractères, 1 415 de 6 caractères, 31 416 de 10 caractères.

- **Les zéros en tête sont conservés** : tous les numéros numériques font 10 caractères, comme dans SAP. Les 1 429 identifiants courts sont alphanumériques, ce qui correspond à la numérotation externe SAP ; ce ne sont pas des numéros tronqués.
- **Aucune normalisation n'est nécessaire** côté LFB1.
- **SUPPLIER** n'est pas contrôlable : la table est vide.

## D. Contrôle d'unicité

| Table | Clé contrôlée | Doublons de clé | Doublons de ligne complète | NULL dans la clé |
|---|---|---|---|---|
| DT_SAP_VENDOR | SUPPLIER | 0, non significatif (table vide) | 0, non significatif | non significatif |
| DT_SAP_VENDOR_TO_COMPANY_CODE | (ACCOUNT_NUMBER_OF_SUPPLIER, COMPANY_CODE) | **0** | 0 (la table n'a que ces 2 colonnes) | 0 |

- La clé composite de LFB1 est **unique en fait** dans l'état actuel de DEV. Cette garantie n'est pas structurelle : l'index n'est pas unique et rien n'empêche un doublon lors d'un prochain chargement.
- Rien ne permet de conclure sur l'unicité de SUPPLIER.

## E. Contrôle de jointure (SUPPLIER = ACCOUNT_NUMBER_OF_SUPPLIER)

| Indicateur | Valeur |
|---|---|
| Types | nvarchar(10) des deux côtés ✅ |
| Collation | `SQL_Latin1_General_CP850_BIN2` des deux côtés ✅ (pas de conflit) |
| Lignes produites par la jointure | **0** |
| Lignes de LFB1 sans fournisseur associé | **32 845 (100 %)** ❌ |
| Orphelins résolus en normalisant casse ou espaces | 0 (sans objet, table fournisseurs vide) |

**Multiplication des lignes :** 28 153 fournisseurs n'ont qu'une société, mais certains en ont jusqu'à 40. La jointure produira une ligne par couple fournisseur/société. Ce comportement est **identique à Oracle** (LFA1 × LFB1) et n'est donc pas une régression, mais il faut en tenir compte avec `Take(1000)`.

Répartition du nombre de sociétés par fournisseur :

| Sociétés | Fournisseurs | Sociétés | Fournisseurs | Sociétés | Fournisseurs |
|---|---|---|---|---|---|
| 1 | 28 153 | 13 | 1 | 26 | 1 |
| 2 | 1 316 | 14 | 9 | 28 | 1 |
| 3 | 187 | 15 | 23 | 29 | 2 |
| 4 | 22 | 16 | 9 | 30 | 1 |
| 5 | 8 | 17 | 2 | 31 | 3 |
| 6 | 7 | 18 | 1 | 32 | 1 |
| 7 | 3 | 20 | 2 | 33 | 1 |
| 8 | 3 | 22 | 1 | 34 | 1 |
| 10 | 1 | 24 | 1 | 35 | 2 |
| | | 25 | 1 | 39 / 40 | 1 / 1 |

## F. Analyse fonctionnelle

Code Oracle existant : `SapHupService.cs`, lignes 400 à 445.

| Élément | SearchVendors / SearchVendorsAsync | GetSearchVendorFromNumber / Async |
|---|---|---|
| Tables | LFA1 jointe à LFB1 sur LIFNR | LFA1 seule |
| Filtre | Si `searchByName` : `Name1.ToUpper().Contains(term.ToUpper())`, sinon `Lifnr.ToUpper().Contains(...)` ; dans les deux cas `Loevm != "X"` | `Lifnr == lifnr` (égalité stricte) |
| Projection | LIFNR, NAME1, LAND1, BUKRS, ORT01 | LIFNR, NAME1, LAND1 |
| Limite | `Take(1000)` | `FirstOrDefault` (le SQL d'origine utilisait `FETCH FIRST 1 ROWS ONLY`) |
| Tri | **aucun** : ordre non déterministe | aucun |

**Adaptations nécessaires pour la collation BIN2 :**

1. **Recherche par nom (`ToUpper().Contains`)** : EF Core la traduit en `UPPER(col) LIKE '%TERM%'`. Le passage par `UPPER` des deux côtés neutralise la sensibilité à la casse de BIN2. Pour les accents, `É` et `E` restent différents en BIN2, comme sous Oracle avec `UPPER` : le comportement serait conservé, à confirmer par un test. `UPPER` empêche par ailleurs l'utilisation de l'index (parcours complet de la table).
2. **Recherche par numéro (`Contains`)** : les numéros sont tous en majuscules (0 minuscule constatée), donc `ToUpper` n'est pas nécessaire côté données. Le conserver ne change pas le résultat.
3. **`Loevm != "X"`** : EF Core le traduit en `(LOEVM <> 'X' OR LOEVM IS NULL)`, ce qui conserve les lignes NULL. Oracle traite `''` comme NULL, contrairement à SQL Server, mais une chaîne vide est incluse dans les deux cas : le résultat est identique.
4. **Égalité sur LIFNR** : en BIN2, la comparaison est exacte, casse et espaces compris. L'appelant doit fournir le numéro **complété par des zéros sur 10 caractères**, comme sous Oracle. Aucune adaptation si les appelants actuels envoient déjà ce format.
5. **Absence de tri avec `Take(1000)` / `FirstOrDefault`** : le résultat n'est pas déterministe, ni sous Oracle ni sous SQL Server, et pourra différer entre les deux bases lors des comparaisons. Ajouter un tri (par exemple LIFNR puis BUKRS) faciliterait la validation croisée, mais modifie le comportement : à décider.

## G. Risques résiduels

| Risque | Gravité |
|---|---|
| **DT_SAP_VENDOR vide en DEV** : chargement Snowflake absent ou incomplet | 🔴 Bloquant |
| Mapping LFA1 non vérifiable sur données (NAME_1, COUNTRY, CITY, CENTRAL_DELETION_FLAG) | 🔴 Bloquant |
| Unicité de SUPPLIER inconnue : `FirstOrDefault` pourrait choisir une ligne au hasard | 🟠 |
| Index non uniques : un doublon LFB1 pourrait apparaître après un rechargement | 🟠 |
| Ordre non déterministe avec `Take(1000)` | 🟡 |
| Accents avec BIN2 et `UPPER` | 🟡 à tester |
| `UPPER(...) LIKE '%x%'` empêche l'utilisation de l'index | 🟡 volume faible (environ 33 000 lignes) |

## Bilan par méthode

| Méthode | Mapping technique | Mapping métier | Types | Qualité des données | Doublons | Collation | Statut |
|---|---|---|---|---|---|---|---|
| SearchVendors / SearchVendorsAsync | ✅ 7 sur 7 | LFB1 ✅, LFA1 à confirmer | ✅ | LFA1 vide ❌ | LFB1 ✅, LFA1 inconnu | `UPPER` à conserver | **BLOCKED** |
| GetSearchVendorFromNumber / Async | ✅ 3 sur 3 | à confirmer | ✅ | LFA1 vide ❌ | unicité de SUPPLIER inconnue | égalité exacte, OK si numéro sur 10 caractères | **BLOCKED** |

## H. Décision

**NO-GO** pour créer les premiers services SQL Server Vendor.

**Motif unique et bloquant :** `DT_SAP_VENDOR` ne contient aucune ligne en DEV. Le reste du périmètre est prêt : types et DTO compatibles, collation homogène, identifiants LFB1 propres avec zéros en tête conservés, aucun doublon.

**Conditions pour passer à GO :**

1. Faire alimenter `DT_SAP_VENDOR` en DEV par l'équipe data / Snowflake.
2. Relancer la même sonde (`%TEMP%\SapHupVendorProbe`), qui couvre déjà SUPPLIER, les NULL, l'unicité, les valeurs de LOEVM et la jointure. Critères attendus : 0 doublon sur SUPPLIER et presque aucun orphelin dans la jointure.
3. Décider s'il faut ajouter un tri déterministe ou conserver strictement le comportement Oracle.
