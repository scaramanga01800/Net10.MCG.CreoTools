# VOpt 8B – Synthèse de migration SapHup (Oracle → SQL Server) et protocole de revalidation

- **Nature :** document d'analyse, version mise à jour de `VOpt6A_Synthese_Migration_SapHup.md` (inchangé). Aucun code, aucun accès base pendant la rédaction.
- **Légende :** **[C]** constaté (mesure ou lecture de code tracée), **[D]** déduit, **[NV]** non vérifié.
- **État des dépôts à la rédaction :** CommonLib `b38c1df` (branche Dev, arbre propre) ; CreoTools `cd5358c` (branche Dev, arbre propre).

## Sources

| Source | Emplacement | Disponibilité |
|---|---|---|
| VOpt 1, 2, 2B, 2C, 2D, 2E, 3B, 6A | `CreoTools\Docs\*.md` | Présents |
| VOpt 3 à 5D | Sondes `%TEMP%\SapHup*` (rapports texte) | Présents, hors dépôt |
| VOpt 7A à 7F | `%TEMP%\SapHup7*` (classements, extractions Oracle ciblées, rapports) | Présents, hors dépôt |
| VOpt 8A | `%TEMP%\SapHup8A\rapport_8A.txt` | Présent, hors dépôt |
| Code | `SapHupSqlService.cs`, `SapHupSqlBatchService.cs`, `SapHupSqlUpdateRequestQueryHelper.cs`, `ISapHupSqlService.cs`, `ISapHupSqlBatchService.cs` (CommonLib.DataBaseAccess) | Lu |

---

## 1. Suivi des 21 méthodes

Les 21 méthodes sont les 15 méthodes unitaires de `ISapHupService` (chacune en sync et async) et les 6 méthodes batch (inventaire du VOpt 1).

**Précision importante :** les services SQL Server créés ne sont **pas** 6 méthodes distinctes validées face à Oracle. Ils sont au nombre de 6 (MARC, AEOI, coût/volume, coût/volume unitaire, `GetUpdateRequestFromPO` unitaire, `GetUpdateRequestFromPOBatch`), tous **PARTIAL**. Les n° 3 et 4 partagent le même code ; les n° 11 et 21 partagent la même requête (`SapHupSqlUpdateRequestQueryHelper`). Aucun n'est validé face à Oracle.

| # | Méthode | Service SQL Server | Tables | Statut | Validé sur données | Validé face à Oracle | Blocage |
|---|---|---|---|---|---|---|---|
| 1 | GetListMaterialMasterViewsByPlant | **Créé** (VOpt 3) | DT_SAP_MATERIAL_PLANT | PARTIAL | [C] Oui, DEV | [C] Non : 9,0 % de couples manquants, 171 « X » devenus NULL (3B) | Périmètre DEV (usines 2191, 2079, 2099) |
| 2 | GetListMaterialMasterRevision | **Créé** (VOpt 4) | DT_SAP_OBJECT_MANAGEMENT_RECORDS_FOR_CHANGE_MASTER | PARTIAL | [C] Oui, DEV (rejeu 49 objets) | [C] Partiel : 2 triplets et 5 objets absents de DEV | Données DEV incomplètes |
| 3 | GetListMaterialMasterCostVolumeInfo | **Créé** (VOpt 5C) | MATERIAL_PLANT, MATERIAL, MATERIAL_VALUATION, MATERIAL_CONSUMPTION | PARTIAL | [C] Oui, DEV : 0 écart face au SQL indépendant | [C] Logique Yconsum identique 129/129 ; 48/177 couples en écart imputés aux données | Resynchronisation DEV, arrondi [NV] |
| 4 | GetMaterialMasterCostVolumeInfo | **Créé** (5C), délègue au n° 3 | idem n° 3 | PARTIAL | [C] Numéro inconnu → null | [NV] | Comme n° 3 |
| 5 | GetAllItemsFromPO | Non créé | EKKO, EKPO, EBAN | PARTIAL | [C] Tables chargées (5 004 781 postes) | Non | Code non porté |
| 6 | GetAllItemsFromPOWithoutPR | Non créé | idem n° 5 | PARTIAL | [C] Tables chargées | Non | Code non porté |
| 7 | GetAllItemsFromPR | Non créé | EBAN, EBKN | PARTIAL | [C] Chargées, 98 % de non-correspondances EBAN/EBKN (2E) | Non | EBAN/EBKN ; KOSTL/FLIEF NULL |
| 8 | GetPurchaseOrderBetweenDates | Non créé | EBAN, EBKN, EKKN | BLOCKED | [C] EKKN : 114 lignes | Non | EKKN quasi vide |
| 9 | GetSearchPurchaseOrderBetweenDates | Non créé | EKKO, EKPO, EKKN | BLOCKED | [C] EKKN : 114 lignes | Non | EKKN quasi vide |
| 10 | GetPurchaseOrderFromPOBetweenDates | Non créé | EKKO, EKPO, EKKN | BLOCKED | [C] EKKN : 114 lignes | Non | EKKN quasi vide |
| 11 | GetUpdateRequestFromPO (sync, async) | **Créé** (VOpt 7B, unitaire) | EKBE (`DT_SAP_PURCHASE_DOCUMENT_HISTORY`), EKPO | **PARTIAL** | [C] Oui, DEV (tests d'intégration) | [C] **Non** : écarts de § 2 ; 5 commandes comparées, 1 seule cohérente (7E) | DEV non représentatif (§ 3), règles EKBE (§ 2) |
| 12 | SearchVendors | Non créé | LFA1, LFB1 | BLOCKED | [C] LFA1 : 0 ligne (VOpt 6A) | Non | LFA1 vide |
| 13 | GetSearchVendorFromNumber | Non créé | LFA1 | BLOCKED | [C] LFA1 : 0 ligne (VOpt 6A) | Non | LFA1 vide |
| 14 | GetEcoViewStatusData | Non créé | Aucune | BLOCKED | Non | Non | Source absente |
| 15 | GetEcoWfTaskData | Non créé | Aucune | BLOCKED | Non | Non | Source absente |
| 16 | GetEcoViewStatusDataBatch | Non créé | Aucune | BLOCKED | Non | Non | Comme n° 14 |
| 17 | GetEcoWfTaskDataBatch | Non créé | Aucune | BLOCKED | Non | Non | Comme n° 15 |
| 18 | GetAllItemsFromPRBatch | Non créé | comme n° 7 | PARTIAL | [C] Comme n° 7 | Non | Comme n° 7 |
| 19 | GetAllItemsFromPRByItemAccountAssignmentBatch | Non créé | comme n° 7, EBKN | PARTIAL | [C] Comme n° 7 | Non | Chemin expérimental à confirmer ou abandonner |
| 20 | GetAllItemsFromPOBatch | Non créé | comme n° 5 | PARTIAL | [C] Comme n° 5 | Non | Code non porté |
| 21 | GetUpdateRequestFromPOBatch | **Créé** (VOpt 7D) | EKBE, EKPO | **PARTIAL** | [C] Oui, DEV (tests unitaires et intégration) | [C] **Non** (batch Oracle unique sur 9 commandes en 7E) | Comme n° 11 ; plafond côté appelant (§ 5) |

> **Mise à jour par rapport à 6A :** les n° 11 et 21 étaient BLOCKED (« EKBE vide »). EKBE est maintenant chargée en DEV (VOpt 7). Les statuts passent à PARTIAL. [NV] La nouvelle volumétrie EKBE de DEV n'est pas rappelée ici ; voir les rapports 7x.

**Bilan :**
- Aucune méthode n'est **READY**.
- 6 services SQL Server sont créés (n° 1, 2, 3/4 partagé, 11, 21), tous **PARTIAL** et aucun validé face à Oracle.
- 8 méthodes PARTIAL non portées et 7 BLOCKED (n° 8, 9, 10, 12, 13, 14, 15, 16, 17 = 9 lignes ; voir tableau).

---

## 2. Écarts connus Oracle / SQL Server

### 2.1 Services MARC, AEOI, coût/volume (inchangés depuis 6A)

Voir `VOpt6A_Synthese_Migration_SapHup.md`, § 2 : blancs espace / NULL, doublons MARA (22 lignes) et MVER (122 256 groupes), PriceKg à poids nul (× 100 000 reproduit), arrondi (au pair côté Oracle [NV], AwayFromZero côté SQL Server), collation BIN2, ordre non garanti, périmètre des données.

### 2.2 EKBE / `GetUpdateRequestFromPO` (nouveau)

| Écart | État | Détail |
|---|---|---|
| **Clé SAP incomplète** | [C] | La clé réelle d'EKBE comporte aussi l'année du document, le document, le poste de document et le type d'historique. La requête filtre sur (EBELN, EBELP) uniquement. |
| **Doublons légitimes** | [C] | Confirmés en 7C : plusieurs lignes EKBE par poste sont normales (types d'historique différents). Le service garde les doublons (aucun DISTINCT, aucune agrégation, aucun tri). |
| **NULL contre « » (espace)** | [C] | Les indicateurs EKBE (ELIKZ, SHKZG, etc.) sont NULL en DEV et « espace » dans Oracle. Décision : **aucune normalisation** dans le service EKBE (voir § 4). |
| **Postes supérieurs à 32 767** | [C] | Un poste non numérique ou supérieur à 32 767 lève `InvalidOperationException`, comme le service unitaire. |
| **Jointure interne sur EKPO** | [C] | EKBE est jointe à EKPO par jointure interne : une ligne EKBE sans EKPO est exclue. [C] Il existe des commandes avec EKBE mais sans EKPO en DEV (6 en 2009, 3 en 2010 ; 155 commandes EKBE sans EKKO, VOpt 7F). |
| **Signe de MENGE_ORDER sur 2 postes (C08)** | [C] | Écart de signe sur 2 postes entre Oracle et DEV. [NV] Cause (donnée ou règle de calcul). |
| **VGABE 8 (C03)** | [C] | Cas particulier du type d'historique 8 relevé en 7E. [NV] Traitement attendu côté consommateur. |
| **Multiplicité EKBE** | [C] | Sur 5 commandes comparées (Z10), 1 seule (Z10_5) a les mêmes postes et les mêmes MENGE_ORDER / NETWR ; l'historique DEV y est deux fois moins nombreux (types 2 absents). |

---

## 3. Constat sur DEV

| # | Point | État | Chiffres |
|---|---|---|---|
| 1 | **Coupure vers le 11 mai 2025** sur EKKO, EKPO, EBAN, MBEW, MVER | **[C]** | EKKO : 2 099 commandes en mai 2025 contre environ 8 000 par mois avant, aucune du 12 au 14 mai (VOpt 7F). EKPO : 43 168 lignes en avril 2025, 12 574 en mai, 35 en juin. EBAN : pic de 109 764 en mai, 28 en juin. MBEW : 537 595 lignes à l'année 2025, 77 à 2026. MVER : 100 866 lignes en 2025, 554 en 2026 (VOpt 8A). |
| 2 | **Hypothèse d'un clone de production** | **[D]** | Compatible avec les points ci-dessus. Les 250 commandes 45xxxxxxxx créées après le 12 mai prolongent la séquence (tous les numéros sont supérieurs au maximum d'avant, aucun inférieur). Aucune numérotation parallèle. L'hypothèse d'un autre système SAP n'est pas soutenue. |
| 3 | **Date exacte et mécanisme de la copie** ; nature des commandes postérieures | **[NV]** | À demander à l'IS (Q11). |
| 4 | **Flux résiduel après mai 2025** | **[C]** | 14 à 70 commandes par mois en 2025-2026 ; EKPO 21 à 418 lignes par mois ; EBAN avec pics isolés (6 732 en mars 2026, 6 582 en novembre 2026). [D] Alimentation ponctuelle ou test, pas un instantané pur. |
| 5 | **Numéros de commande réutilisés (Z10_1 à Z10_4)** | **[C]** pour les écarts ; **[D]** pour la cause | Pour 4 commandes sur 5 de type ZNB ≥ 2010 : postes, quantités et montants différents entre Oracle et DEV (ex. : 6 postes Oracle contre 1 en DEV). [D] Documents différents portant le même numéro (hypothèse retenue). [NV] Comparaison par matériau (MATNR absent des fichiers 7E). |
| 6 | **Commandes C22 et C23 absentes de DEV** | **[C]** | Absentes d'EKKO DEV. Leurs numéros sont supérieurs au plus grand numéro 45xxxxxxxx de DEV (offsets −8 et −9 par rapport au dernier). [D] Créées dans SAP après la dernière charge de DEV. |
| 7 | **Données 2009** | **[C]** | EKPO.CHANGED_ON et EKKO.CREATED_ON minimaux : 2009-03-26. Les 13 commandes lues dans Oracle sans EKPO côté Oracle ont des EKPO dans DEV (1 à 6 postes). [D] Limite de la lecture Oracle, pas absence du poste. |
| 8 | **Unicité** | **[C]** | EKKO : 1 252 978 lignes, 0 EBELN en double. EKPO : 5 004 781 lignes, 0 couple en double. 10 223 numéros non purement numériques (préfixes FR, CN, IT, IN, OC). |
| 9 | **Aucune colonne ne trahit plusieurs sources** | **[C]** | Aucune colonne EKKO d'origine ou de client. |

**Conséquence :** DEV actuel ne peut pas servir de référence d'équivalence pour les commandes postérieures au 1er mai 2025, ni pour les numéros réutilisés (voir § 7).

---

## 4. Règles de normalisation (blancs SAP)

Constat général **[C]** : dans DEV, les blancs SAP sont des **NULL** ; dans Oracle, ils sont des **« espace »** (mesuré sur QMATV, REVLV, KOSTL, FLIEF, LIFNR, AUFNR, ELIKZ, SHKZG).

| Propriété | Colonne SQL Server | NULL en DEV | Valeur Oracle | Décision |
|---|---|---|---|---|
| QMATV (ISQUALITYVIEW) | INSPECTION_SETUP | [C] NULL majoritaire | Espace | **Décidé** : transmis brut (équivalent pour `== "X"`), sous réserve de Q1 |
| REVLV / REVISION (AEOI) | REVISION_LEVEL | [C] 19,8 % | Espace | **Décidé et implémenté** : normalisation « espace » (AEOI) |
| KOSTL | …_ACCOUNT.COST_CENTER | [C] 53,88 % (PURCHASE_REQUISITION_ACCOUNT) | [C] Espace 16/16 | **À décider** (achats) |
| FLIEF | PURCHASE_REQUISITION.FIXED_VENDOR | [C] 1,74 % | [C] Espace 9, valeur 7 | **À décider** (achats) |
| LIFNR (DA) | PURCHASE_REQUISITION.DESIRED_VENDOR | [C] 87,82 % | [C] Espace 16/16 | **À décider** (achats) ; garder les 10 caractères pour les égalités |
| AUFNR | …_ACCOUNT.ORDER_NUMBER | [NV] taux non mesuré dans 6A | [C] Espace 16/16 | **À décider**, mesure à faire |
| ELIKZ | EKBE : DELIVERY_COMPLETED | [C] NULL en DEV, espace Oracle | Espace | **Décidé : aucune normalisation** dans le service EKBE |
| SHKZG | EKBE : DEBIT_CREDIT_INDICATOR | [C] NULL en DEV, espace Oracle | Espace | **Décidé : aucune normalisation** dans le service EKBE |
| BSART | PURCHASING_DOCUMENT_TYPE | [C] 0 % | Valeur | Aucune normalisation nécessaire |
| EcoDesc | Aucune | Sans objet | Non lu | Bloqué (vues ECO absentes) |

**Décisions à prendre (achats) :** normaliser KOSTL, FLIEF, LIFNR et AUFNR dans le service SQL Server ou dans les applications. Sans décision, risque de `NullReferenceException` côté consommateurs (§ 6, points 1 et 2).

---

## 5. Service batch `GetUpdateRequestFromPOBatch`

| Point | État | Détail |
|---|---|---|
| Taille de lot | **[C]** | Borne **1 à 500** (`MaxBatchSize = 500`, valeur par défaut 500). `ArgumentOutOfRangeException` hors borne, avant toute requête. |
| Clés | **[C]** | Normalisées et dédoublonnées ; dictionnaire ordinal ; liste vide si aucune ligne. |
| Lignes | **[C]** | Aucun DISTINCT, aucun tri, aucun plafond de lignes ; doublons conservés. |
| Mémoire mesurée | **[C]** | Environ **340 à 400 Mo retenus** pour environ **714 000 lignes** avec les 30 plus grosses commandes. |
| Plafond de lignes ou de commandes massives | **[NV]** | Aucun plafond dans le service. **À prévoir côté appelant en phase 2** (§ 6). |
| Équivalence Oracle | **[C]** | Un seul appel batch Oracle sur 9 commandes (7E). Statut **PARTIAL**, aucune équivalence démontrée. |

---

## 6. Adaptations à prévoir en phase 2 (applications)

Les points 1 à 8 viennent de 6A (inchangés). Les points 9 à 11 sont nouveaux.

| # | Élément | Constat | Adaptation |
|---|---|---|---|
| 1 | `PurchaseOrderFollowUpViewModel.cs` (`GetPurchaseOrderVendorFromNumber`) | [C] Numéro fournisseur utilisé sans garde NULL/blanc | Garde NULL ou blanc |
| 2 | `PurchaseOrderSapSyncService.cs` (`GetPurchaseOrderCostCenterFromNumber`) | [C] `number.TrimStart('0')` lève une exception si `number` est NULL ; KOSTL NULL à 53,88 % | Garde NULL ou normalisation dans le service |
| 3 | `SapCostVolumeInfo.cs` | [C] PDATL formaté en monnaie (« 2 025,00 € ») | Format d'année ; à valider côté métier |
| 4 | Type `byte?` de `Mbew.Pdatl` | [C] 83 valeurs hors plage byte côté Oracle | Corriger l'entité si lue hors projection |
| 5 | 16 échecs dans `SapHupServiceTests` | [C] Antérieurs à la migration (DbContext via DI) | Réécrire via DI ou marquer en tests d'intégration |
| 6 | Choix du fournisseur Oracle / SQL Server | [C] Deux interfaces, aucune bascule unifiée | Point de sélection par domaine |
| 7 | Durée de vie DI | [C] Singleton ; le service SQL utilise `IDbContextFactory` | Vérifier le service Oracle |
| 8 | Nommage « Oracle* » (routeur, shadow) | [C] Utilisé quel que soit le fournisseur | Renommer en noms neutres |
| 9 | **Limitation de taille de lot pour les commandes massives** | [C] Le batch ne plafonne pas les lignes (§ 5) | Plafond de commandes ou de lignes par appel, côté appelant (`PurchaseOrderSapSyncService`) ; arrêt ou découpage au-delà |
| 10 | **Valeurs par défaut de période du consommateur** | [C] `PoCreatedAfter` : aujourd'hui − 7 jours ; `CreateSapRequestFromDate` : − 15 jours ; `ChartPoCreatedAfter` : − 2 mois (analyse statique 7F). Aucune borne minimale dans `ValidateDateRange` (seulement `fromDate <= toDate`). | Documenter ces défauts comme plage nominale ; décider d'une borne minimale ou d'un avertissement si l'utilisateur saisit une période très ancienne ou très longue |
| 11 | **Historique antérieur à 2010 ou autour de mai 2025** | [D] Atteignable seulement par saisie volontaire | À prendre en compte dans les tests de phase 2 |

---

## 7. Protocole de revalidation face à Oracle

### 7.1 Où revalider

- **[Décision] Revalider sur SQL Server PROD, ou sur un DEV rechargé.** Pas sur le DEV actuel (coupure de mai 2025, numéros réutilisés, § 3).
- **[Règle pour le DEV actuel]** Ne comparer que des commandes **créées et non modifiées avant le 2025-05-01**.
- **[NV]** Accès PROD SQL Server : à demander explicitement avant toute lecture.

### 7.2 Mode opératoire (inchangé depuis 6A)

- Lecture Oracle en lecture seule, uniquement via les méthodes existantes de `SapHupService`, budget d'appels plafonné.
- Aucun numéro dans les rapports ; les détails restent dans des fichiers hors dépôt.
- La sonde enregistre toutes les lignes (Oracle, SQL sync et async) et un rapport agrégé.
- Lots par domaine : voir `VOpt6A_Synthese_Migration_SapHup.md`, § 6.2. Ajouter un lot **EKBE** : commandes de plusieurs types (NB, ZNB), avec postes multiples, VGABE 8 et signes H, créées avant le 2025-05-01.

### 7.3 Critères d'acceptation (à compléter par le métier)

| Critère | MARC | AEOI | Coût/volume | EKBE / UpdateRequest (unitaire et batch) | Décision métier |
|---|---|---|---|---|---|
| Couples présents d'un seul côté (max %) | ☐ ___ % | ☐ ___ % | ☐ ___ % | ☐ ___ % | ☐ |
| Valeurs différentes hors blancs (max) | ☐ ___ | ☐ ___ | ☐ ___ | ☐ ___ | ☐ |
| Espace Oracle ↔ NULL SQL accepté ? | ☐ Oui ☐ Non | ☐ (déjà normalisé) | ☐ Sans objet | ☐ Oui ☐ Non | ☐ |
| Écart d'arrondi de 0,01 accepté ? | Sans objet | Sans objet | ☐ Oui ☐ Non | Sans objet | ☐ |
| Tolérance Standard / PDATL | Sans objet | Sans objet | ☐ ___ | Sans objet | ☐ |
| Ordre des lignes exigé ? | ☐ | ☐ (tri ordinal) | ☐ | ☐ | ☐ |
| Doublons EKBE légitimes conservés ? | Sans objet | Sans objet | Sans objet | ☐ Oui ☐ Non | ☐ |
| Signe de MENGE_ORDER et VGABE 8 acceptés ? | Sans objet | Sans objet | Sans objet | ☐ Oui ☐ Non | ☐ |
| Plafond de commandes massives (phase 2) | Sans objet | Sans objet | Sans objet | ☐ ___ | ☐ |
| Sync = async | Obligatoire | Obligatoire | Obligatoire | Obligatoire | Acquis |

### 7.4 Sortie attendue

- Une ligne par méthode : READY, PARTIAL ou BLOCKED, avec critères remplis ou non.
- GO ou NO-GO de bascule, par domaine.

---

## 8. Questions ouvertes pour l'équipe data / l'IS (version consolidée)

| # | Question | Origine | État |
|---|---|---|---|
| Q1 | Pourquoi des « X » de QMATV deviennent-ils NULL dans INSPECTION_SETUP (171 cas) ? | 3B | Ouverte |
| Q2 | Périmètre d'extraction : usines 2191, 2079, 2099 partiellement absentes de MARC | 3B, 5B | Ouverte |
| Q3 | LFA1 (DT_SAP_VENDOR) vide : chargement prévu ? Unicité de SUPPLIER ? | 2C, 2E, 6A | Ouverte |
| Q4 | EKKN à 114 lignes ; périmètre de la table historique EKBE de DEV (types 1 et 2, signes, lignes absentes) | 2E, 7 | Ouverte |
| Q5 | Vues ECO : source cible ? | 2B, 2D | Ouverte |
| Q6 | 98 % de non-correspondances EBAN ↔ EBKN | 2E | Ouverte |
| Q7 | Colonne ZAHLR absente de MVER : volontaire ? | 5A, 5D | Ouverte, impact nul démontré sur l'échantillon |
| Q8 | 22 lignes en double dans DT_SAP_MATERIAL | 2E, 5B | Ouverte, neutralisée par le service |
| Q9 | Blancs SAP convertis en NULL : règle générale de la chaîne Snowflake (KOSTL, FLIEF, LIFNR, AUFNR, QMATV, REVLV, ELIKZ, SHKZG) ? | 4x, 5B, 7 | Ouverte |
| Q10 | Fraîcheur et calendrier de resynchronisation de DEV | 3B, 5D | Ouverte, prérequis du protocole § 7 |
| **Q11** | **DEV est-il un clone de production figé vers le 11 mai 2025 ? Date exacte et mécanisme de la copie ? Pourquoi des commandes créées après cette date (250 commandes 45xxxxxxxx, dates jusqu'en novembre 2026) et des pics isolés dans EBAN ? Les numéros de commande Z10_1 à Z10_4 sont-ils réutilisés entre systèmes ? Les commandes C22 et C23 sont-elles attendues dans DEV ?** | 7F, 8A | **Ouverte, nouvelle** |
| Q12 | Les préfixes FR, CN, IT, IN, OC sont-ils d'anciens systèmes absorbés ? Oracle les contient-il aussi ? | 7F | Ouverte |

---

## 9. Risques résiduels et décisions en attente

1. **Équivalence Oracle non démontrée** pour les 6 services créés. [C] DEV est décalé (§ 3), et les 5 commandes EKBE comparées montrent 4 écarts importants.
2. **Écarts EKBE** (§ 2.2) : signe de MENGE_ORDER (C08), VGABE 8 (C03), jointure interne sur EKPO.
3. **Arrondi** : comportement Oracle [NV].
4. **QMATV « X » devenus NULL (171 cas)** : impact fonctionnel tant que Q1 est ouverte.
5. **Normalisation des blancs** (KOSTL, FLIEF, LIFNR, AUFNR) à décider avant de porter les méthodes achats.
6. **Méthodes BLOCKED** : LFA1 vide, EKKN quasi vide, vues ECO absentes.
7. **FISCAL_YEAR comparé en texte** : sûr pour 4 chiffres en DEV, [NV] en production.
8. **Doublons MVER et MARA** absorbés par le service ; un changement de la chaîne Snowflake pourrait modifier les résultats.
9. **Batch sans plafond de lignes** (§ 5) : ~340 à 400 Mo retenus pour ~714 000 lignes ; plafond à prévoir côté appelant.
10. **16 tests Oracle en échec** : non-régression Oracle non couverte.
11. **DI Singleton** : à vérifier pour le service Oracle.
12. **Décisions métier en attente :** format d'affichage de PDATL ; maintien de PriceKg × 100 000 à poids nul ; critères du § 7.3 ; lieu de normalisation des blancs ; plafond de lot en phase 2.
