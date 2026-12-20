# Compte Rendu TP4 — Architecture en couches, Repository générique et Identity

## Réponses aux questions (Q1 → Q11)

### Q1. Résolution de `IGenericRepository<T>` avec deux (ou trois) `DbContext`
- **Pourquoi l'exception `InvalidOperationException` se produit :**
  Si `GenericRepository<T>` injecte `DbContext` (classe de base) dans son constructeur alors que plusieurs sous-classes (`CatalogDbContext`, `RentalDbContext`, `AppIdentityDbContext`) sont enregistrées dans le conteneur DI, ASP.NET Core ne sait pas lequel injecter, car `DbContext` lui-même n'est pas enregistré en tant que service.
- **Solution retenue (`TP4/Repositories/GenericRepository.cs`) :**
  `GenericRepository<T>` injecte explicitement `CatalogDbContext` pour les entités du catalogue (`Movie`, `Genre`), et un repository dédié (`RentalRepository`) injecte `RentalDbContext` pour les entités de location (`Customer`, `Rental`).
- **Alternative possible :**
  Paramétrer le repository générique par le type de contexte (`IGenericRepository<TEntity, TContext>` / `GenericRepository<TEntity, TContext> where TContext : DbContext`), ce qui permet de réutiliser le même code générique pour plusieurs `DbContext`, au prix d'signatures plus lourdes dans les services.

---

### Q2. Où appeler `SaveChangesAsync()` ?
- **Dans le Service ou via une classe dédiée `UnitOfWork` (et non dans le Repository).**
- **Justification :** Une opération métier peut modifier plusieurs agrégats ou repositories dans une même transaction logique (ex. création d'un `Customer` ou mise à jour de plusieurs entités). Si chaque méthode `AddAsync`/`Update` du repository appelait `SaveChangesAsync()`, il serait impossible de regrouper plusieurs modifications atomiquement. Dans ce projet, `IUnitOfWork<TContext>` (`TP4/Data/UnitOfWork.cs`) centralise `SaveChangesAsync()` et est appelé par la couche Service (`MovieService`, `GenreService`, `RentalService`, `AccountRegistrationService`).

---

### Q3. Pourquoi `IReviewRepository` (MongoDB) ne doit-il pas hériter d'`IGenericRepository<T>` ?
- `IGenericRepository<T>` expose `IQueryable<T> Query()` et s'appuie sur le modèle relationnel EF Core (suivi de changement `ChangeTracker`, `DbSet<T>`, `Update`/`Remove` synchrones suivis d'un `UnitOfWork.SaveChangesAsync()`).
- MongoDB (`MongoDB.Driver`) fonctionne par documents BSON, collections (`IMongoCollection<Review>`), requêtes asynchrone sans `UnitOfWork` ni `ChangeTracker` EF Core. Faire hériter `IReviewRepository` d'`IGenericRepository<Review>` violerait le **principe de ségrégation des interfaces (ISP)** et **Liskov (LSP)**, car plusieurs méthodes n'auraient pas de sens ou lèveraient `NotSupportedException`.

---

### Q4. Service traversant deux `DbContext` (`CatalogDbContext` et `RentalDbContext`)
- **Pourquoi un `join` LINQ direct entre les deux contextes échoue :**
  EF Core ne peut traduire une requête LINQ en un seul SQL que si toutes les tables proviennent du **même `DbContext`** (et donc du même modèle et de la même connexion). Un `join` entre deux `DbContext` distincts ne peut pas être compilé en SQL par EF Core.
- **Stratégie en deux requêtes (évitant le problème N+1) :**
  Dans `RentalService.GetRentalHistoryAsync(customerId)` :
  1. Requête 1 sur `RentalDbContext` : récupérer les locations du client (`Where(r => r.CustomerId == customerId)`).
  2. Extraire la liste distincte des `MovieId` (`rentals.Select(r => r.MovieId).Distinct().ToArray()`).
  3. Requête 2 sur `CatalogDbContext` : charger tous les films correspondants en une seule requête (`WHERE Id IN (...)` via `GetByIdsAsync`), puis faire la jointure en mémoire avec un `Dictionary<int, string>`.
  Cela fait exactement **2 requêtes SQL** au lieu de `1 + N` requêtes.

---

### Q5. `MovieService` enregistré en `Singleton` (Captive Dependency)
- **Comportement :** En mode `Development`, ASP.NET Core lève au démarrage une `AggregateException` / `InvalidOperationException` :
  > *Cannot consume scoped service 'TP4.Repositories.IMovieRepository' from singleton 'TP4.Services.IMovieService'.*
- **Explication :** Un `DbContext` (et donc les repositories qui l'injectent) est enregistré en **Scoped** (une instance par requête HTTP, non thread-safe). Si `MovieService` était **Singleton** (une seule instance pour toute la durée de vie de l'application), il capturerait une instance `Scoped` pour toujours (**captive dependency**), provoquant des fuites mémoire, des données périmées et des crashs de concurrence entre requêtes HTTP simultanées.

---

### Q6. Où placer Identity ? (`AppIdentityDbContext` dédié)
- **Choix retenu :** Un 3ᵉ contexte dédié `AppIdentityDbContext : IdentityDbContext<ApplicationUser>` (`TP4IdentityDb`).
- **Justification :**
  - `CatalogDbContext` gère uniquement le catalogue public (`Movies`, `Genres`).
  - `RentalDbContext` gère les données métier de location (`Customers`, `Rentals`).
  - `AppIdentityDbContext` isole les tables d'authentification/autorisation (`AspNetUsers`, `AspNetRoles`, etc.) selon le principe de responsabilité unique (SRP). Cela permet d'évoluer, sauvegarder ou migrer l'authentification indépendamment du métier.
- **Clé `ApplicationUser.CustomerId` sans FK SQL :** `ApplicationUser` et `Customer` vivent dans deux bases différentes (`TP4IdentityDb` et `TP4CinemaDb`), donc SQL Server ne permet pas de contrainte `FOREIGN KEY` inter-bases ; l'intégrité est assurée applicativement par `AccountRegistrationService`.

---

### Q7. Inversion de `UseAuthentication()` et `UseAuthorization()`
- Si `app.UseAuthorization()` est appelé **avant** `app.UseAuthentication()`, le middleware d'autorisation s'exécute alors que `HttpContext.User` n'a pas encore été peuplé par le cookie/schéma d'authentification.
- **Comportement observé :** Même un utilisateur connecté (Admin ou Customer) est considéré comme anonyme (`User.Identity.IsAuthenticated == false`) et est systématiquement redirigé vers la page de connexion (`302` vers `/Identity/Account/Login`) sur toute route `[Authorize]`.

---

### Q8. Inscription liée au client sur deux bases (`ApplicationUser` + `Customer`)
- **Problème :** Si l'écriture du `Customer` réussit dans `RentalDbContext` mais que la création de l'`ApplicationUser` ou l'attribution du rôle `Customer` échoue dans `AppIdentityDbContext`, on se retrouve avec un client orphelin (ou un utilisateur sans rôle).
- **Stratégies :**
  1. **Compensation (implémentée dans `AccountRegistrationService.RegisterCustomerAsync`) :** Si `CreateAsync` ou `AddToRoleAsync` échoue, on annule explicitement en supprimant le `Customer` créé (et le `User` si déjà créé).
  2. **Création paresseuse (lazy) :** Créer uniquement l'`ApplicationUser` à l'inscription et créer le `Customer` lors de la première location s'il n'existe pas encore.

---

### Q9. Différence HTTP : non connecté vs connecté sans le bon rôle (`[Authorize(Roles = "Admin")]`)
- **Utilisateur non connecté (anonyme) :** Reçoit une **redirection `302 Found`** vers `/Identity/Account/Login?ReturnUrl=...` (comportement `Challenge` du schéma Cookie Identity ; sur une API ce serait `401 Unauthorized`).
- **Utilisateur connecté sans le rôle `Admin` (ex. `Customer`) :** Reçoit une **redirection `302 Found`** vers `/Identity/Account/AccessDenied?ReturnUrl=...` qui affiche la page *Access Denied* (`403 Forbidden` sur une API).

---

### Q10. Concurrence sur la location (`[Timestamp]` / `RowVersion`)
- **Scénario de double location sans protection :**
  1. Client A et Client B lisent `Movie(Id=1)` avec `IsAvailable == true`.
  2. Client A met `IsAvailable = false` et appelle `SaveChangesAsync()`.
  3. Client B met aussi `IsAvailable = false` et appelle `SaveChangesAsync()` — sans jeton de concurrence, la seconde mise à jour réussit silencieusement et crée un second `Rental` pour le même film.
- **Protection implémentée (`TP4/Models/Movie.cs` & `RentalService.cs`) :**
  Propriété `[Timestamp] public byte[] RowVersion { get; set; }` sur `Movie`. EF Core ajoute `AND [RowVersion] = @p` dans l'`UPDATE`. Le second client reçoit `0` ligne affectée, EF Core lève `DbUpdateConcurrencyException`, capturée dans `RentalService.RentMovieAsync`, qui retourne un message métier propre (*« Un autre client vient de louer ce film. Actualisez le catalogue. »*).

---

### Q11. Faille de sécurité sur `Rental/Details/{id}` (IDOR)
- **Classe de vulnérabilité :** **IDOR (Insecure Direct Object Reference)** — contrôle d'accès défaillant au niveau objet (*Broken Object Level Authorization*, OWASP API1 / A01).
- **Correction (`RentalService.GetRentalDetailsForCustomerAsync`) :**
  La requête filtre explicitement par identifiant de location **et** par propriétaire :
  `.Where(item => item.Id == rentalId && item.CustomerId == customerId)`.
  Si un client tente d'accéder à la location d'un autre client, le service renvoie `null` et le contrôleur retourne `404 NotFound`.

---

## Pagination LINQ (Requête n°4 — `ToQueryString()`)

- **Requête paginée (`Skip` / `Take` avant `ToListAsync()`) — Exécution différée :**
  EF Core traduit `Skip(0).Take(5)` directement en SQL avec `OFFSET @__p_1 ROWS FETCH NEXT @__p_2 ROWS ONLY`. Seules les 5 lignes de la page demandée sont transférées depuis SQL Server.

```sql
DECLARE @__genreId_0 int = 1;
DECLARE @__p_1 int = 0;
DECLARE @__p_2 int = 5;

SELECT [m].[Id], [m].[GenreId], [m].[Name], [g].[Name] AS [GenreName], [m].[IsAvailable]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @__genreId_0
ORDER BY [m].[Name], [g].[Name]
OFFSET @__p_1 ROWS FETCH NEXT @__p_2 ROWS ONLY
```

- **Requête avec `ToList()` placé trop tôt (`GetAvailableByGenreWithPrematureMaterializationAsync`) — Exécution immédiate :**
  `ToListAsync()` exécute la requête **immédiatement** sans `OFFSET`/`FETCH`, chargeant toutes les lignes correspondantes en mémoire (y compris `RowVersion` et toutes les colonnes) avant d'appliquer `Skip`/`Take` côté C# (LINQ to Objects).

```sql
DECLARE @__genreId_0 int = 1;

SELECT [m].[Id], [m].[GenreId], [m].[IsAvailable], [m].[Name], [m].[RowVersion], [g].[Id], [g].[Name]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
WHERE [m].[IsAvailable] = CAST(1 AS bit) AND [m].[GenreId] = @__genreId_0
ORDER BY [m].[Name], [g].[Name]
```

---

## Scénario III — Vérification fonctionnelle et captures

| N° | Scénario | Résultat attendu | Capture |
|---:|---|---|---|
| 1 | Anonyme ouvre le catalogue (`/Movie`) | Liste affichée, pas de lien « Mes locations » | ![Anonyme catalogue](captures/01-anonyme-catalogue.png) |
| 2 | Anonyme tente `/Rental/MesLocations` | Redirection vers la connexion (`302`) | ![Redirection login](captures/02-anonyme-redirect-login.png) |
| 3 | Inscription avec ville (`/Identity/Account/Register`) | Utilisateur (`AspNetUsers`) + `Customer` créés | ![Inscription avec ville](captures/03-inscription-ville.png) |
| 4 | Client loue un film disponible | `Rental` créé, film passe à `Indisponible` | ![Location créée](captures/04-location-creee.png) |
| 5 | Même client loue le même film | Refus avec message métier | ![Refus relouer](captures/05-relouer-refus.png) |
| 6 | Client tente `/Genre/Create` | Accès refusé (`AccessDenied`) | ![Accès refusé](captures/06-client-acces-refuse.png) |
| 7 | Admin crée un genre | Succès | ![Admin genre](captures/07-admin-genre-cree.png) |
| 8 | Admin ouvre `/UserManagement` | E-mails et villes affichés | ![Admin utilisateurs](captures/08-admin-utilisateurs.png) |

### Base Identity (`AspNet*` + colonne `City`)
![Tables AspNet et City](captures/09-tables-aspnet-city.png)

---

## Ce qui n'a pas marché et comment je l'ai résolu

1. **Résolution de `IGenericRepository<T>` avec plusieurs `DbContext` :**
   - *Problème :* L'injection directe de `DbContext` dans `GenericRepository<T>` échoue (`InvalidOperationException`) car `CatalogDbContext`, `RentalDbContext` et `AppIdentityDbContext` sont enregistrés séparément.
   - *Solution :* Injection explicite de `CatalogDbContext` dans `GenericRepository<T>`, et création de `RentalRepository` dédié à `RentalDbContext`.
2. **Modification d'un film (`MovieController.Edit`) écrasant `IsAvailable` :**
   - *Problème :* Le binding partiel `[Bind("Id,Name,GenreId,RowVersion")]` réinitialisait `IsAvailable` à `true` lors d'un `Update`.
   - *Solution :* Chargement de l'entité suivie dans `MovieService.UpdateAsync`, mise à jour uniquement de `Name` et `GenreId`, et application du `RowVersion` d'origine pour conserver la détection de concurrence optimiste.
3. **Case à cocher `Disponibles uniquement` (`Views/Movie/Index.cshtml`) :**
   - *Problème :* `for="onlyAvailable"` ne correspondait pas à l'id généré `OnlyAvailable`.
   - *Solution :* Remplacement par `asp-for="OnlyAvailable"` sur le `<label>`.
