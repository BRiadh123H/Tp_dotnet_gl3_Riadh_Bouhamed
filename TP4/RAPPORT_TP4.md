# TP4 — Architecture en couches, Repository générique et Identity

Dépôt Git : https://github.com/BRiadh123H/Tp_dotnet_gl3_Riadh_Bouhamed

## Réponses

### Q1 — Plusieurs DbContext

`GenericRepository<T>` reçoit `CatalogDbContext` pour les films et les genres. `RentalRepository` reçoit `RentalDbContext` pour les clients et les locations. Cette séparation évite l'erreur causée par l'injection de `DbContext` lorsque plusieurs contextes sont enregistrés dans le conteneur.

Une autre possibilité serait `IGenericRepository<T, TContext>` avec `where TContext : DbContext`. Elle est plus générale, mais les signatures des services deviennent plus lourdes.

### Q2 — SaveChangesAsync

`SaveChangesAsync()` est centralisé dans `IUnitOfWork<TContext>` puis appelé depuis les services. Cette position permet de regrouper plusieurs modifications dans une même transaction logique. Il ne doit pas être appelé automatiquement à chaque opération du repository.

### Q3 — Repository MongoDB

`IReviewRepository` ne dérive pas de `IGenericRepository<T>`. Les avis MongoDB sont des documents manipulés avec `IMongoCollection<Review>`, sans `ChangeTracker`, `DbSet` ni `SaveChangesAsync`. Réutiliser le repository EF Core ici introduirait des méthodes qui n'ont pas de sens pour MongoDB.

### Q4 — Historique sur deux bases

EF Core ne peut pas joindre `Rental` et `Movie` dans une seule requête SQL : les données viennent de `RentalDbContext` et `CatalogDbContext`.

`RentalService.GetRentalHistoryAsync()` effectue deux requêtes :

1. récupérer les locations du client dans `RentalDbContext` ;
2. récupérer les films correspondant aux `MovieId` trouvés avec un filtre `WHERE Id IN (...)` dans `CatalogDbContext`.

Les résultats sont ensuite associés en mémoire. Cette solution évite une requête supplémentaire pour chaque location.

### Q5 — Durée de vie Singleton

`MovieService` ne doit pas être enregistré en `Singleton`. Il utilise des services reposant sur des `DbContext` de portée `Scoped`. Un Singleton conserverait une instance Scoped pendant toute la durée de vie de l'application : c'est une captive dependency. ASP.NET Core détecte généralement cette configuration en environnement de développement.

### Q6 — Choix d'un contexte Identity

Le projet utilise un troisième contexte, `AppIdentityDbContext : IdentityDbContext<ApplicationUser>`. Il contient les tables ASP.NET Identity.

`ApplicationUser.CustomerId` n'a pas de clé étrangère SQL vers `Customer`, car l'utilisateur est stocké dans `TP4IdentityDb` tandis que le client est stocké dans `TP4CinemaDb`. Le lien est vérifié par le code de l'application.

### Q7 — Ordre des middlewares

`UseAuthentication()` précède `UseAuthorization()`. Dans le cas inverse, l'autorisation peut voir `HttpIdentity.User` avant que l'utilisateur authentifié ait été chargé. Les utilisateurs sont alors traités comme anonymes, même avec un cookie valide.

### Q8 — Inscription et création du client

`AccountRegistrationService` utilise une compensation : le `Customer` est créé, puis l'utilisateur Identity est créé. Si l'une des étapes échoue, les éléments déjà créés sont supprimés afin d'éviter un utilisateur sans client ou un client orphelin.

### Q9 — Anonyme et mauvais rôle

- utilisateur anonyme : HTTP 302 vers `/Identity/Account/Login` ;
- utilisateur connecté mais sans le rôle demandé : HTTP 302 vers `/Identity/Account/AccessDenied`.

Sur une API, les résultats correspondants seraient généralement 401 pour l'anonyme et 403 pour un utilisateur non autorisé.

### Q10 — Concurrence lors de la location

Sans protection, deux clients peuvent lire un film avec `IsAvailable = true`, puis chacun mettre cette propriété à `false` et créer une location.

Le projet utilise `RowVersion` sur `Movie`. EF Core ajoute automatiquement la valeur de concurrence à l'instruction `UPDATE`. Si un autre client a déjà modifié le film, EF Core retourne `DbUpdateConcurrencyException`. `RentalService` transforme cette exception en message : « Un autre client vient de louer ce film. Actualisez le catalogue. »

### Q11 — IDOR

L'action `Rental/Details/{id}` vérifie à la fois `Rental.Id` et `CustomerId` du client connecté. Un client qui modifie l'identifiant dans l'adresse ne peut donc pas consulter une location appartenant à un autre client. Dans ce cas, le service retourne `null` et le contrôleur retourne `404`.

Cette vulnérabilité est une IDOR (*Insecure Direct Object Reference*), également appelée contrôle d'autorisation insuffisant au niveau objet.

## Pagination LINQ

La bonne requête applique `Skip` puis `Take` avant `ToListAsync()`. La pagination apparaît dans le SQL avec `OFFSET/FETCH` et seules les lignes demandées sont récupérées.

```sql
SELECT [m].[Id], [m].[GenreId], [m].[Name],
       [g].[Name] AS [GenreName], [m].[IsAvailable]
FROM [Movies] AS [m]
INNER JOIN [Genres] AS [g] ON [m].[GenreId] = [g].[Id]
WHERE [m].[IsAvailable] = CAST(1 AS bit)
  AND [m].[GenreId] = @__genreId_0
ORDER BY [m].[Name], [g].[Name]
OFFSET @__p_1 ROWS FETCH NEXT @__p_2 ROWS ONLY
```

Si `ToList()` est appelé avant `Skip/Take`, toutes les lignes correspondant au filtre sont d'abord chargées en mémoire. `Skip/Take` est ensuite exécuté en LINQ to Objects, sans pagination dans le SQL.

![Pagination LINQ et SQL](captures/tp4-pagination.png)

## Vérification avec l'application

| Cas | Résultat |
|---|---|
| Catalogue anonyme | Le catalogue reste accessible |
| Connexion | Le formulaire Identity permet de se connecter |
| Inscription | Le formulaire demande l'e-mail, la ville et le mot de passe |
| Fiche film anonyme | Le bouton de location invite à se connecter |
| Fiche film connecté | Les informations du film sont affichées avec le compte connecté |

### Catalogue connecté

![Catalogue connecté](captures/tp4-catalogue-connecte.png)

### Mes locations

![Mes locations](captures/tp4-mes-locations.png)

### Statistiques

![Nombre de films par genre](captures/tp4-statistiques.png)

### Page de connexion

![Connexion](captures/tp4-page-login.png)

### Inscription avec la ville

![Inscription](captures/tp4-inscription-ville.png)

### Fiche disponible pour un visiteur

![Fiche anonyme](captures/tp4-fiche-anonyme.png)

### Fiche affichée pour un client connecté

![Fiche client](captures/tp4-fiche-client.png)

## Problèmes rencontrés

- L'injection de `DbContext` dans `GenericRepository<T>` échouait avec plusieurs contextes. J'ai injecté le contexte adapté à chaque repository.
- Le formulaire d'édition initial réinitialisait `IsAvailable` à `true`. J'ai conservé la valeur existante et limité la modification aux champs `Name` et `GenreId`.
- Le libellé de la case « Disponibles uniquement » utilisait un mauvais identifiant. J'ai remplacé `for="onlyAvailable"` par `asp-for="OnlyAvailable"`.
