# Cinema content management

## Setup

1. Configure the CinemaDb SQL Server connection string and JwtSettings for your environment. Set JwtSettings:SecretKey with dotnet user-secrets in Development or the JwtSettings__SecretKey environment variable in deployment. Use a random secret of at least 32 bytes.
2. Review the EF migrations, then run `dotnet ef database update` against the intended database.
3. Run `dotnet run` and open `/Management` or choose Content management in the dashboard.
4. Register an account using `POST /api/auth/register`. An administrator must assign that account the Manager or Admin role before it can change content. Registration assigns User by default.

For a local development database, an authorized database administrator can assign the Manager role to a registered account with the following SQL. Replace the email with the intended account.

```sql
INSERT INTO UserRoles (UserId, RoleId, Id)
SELECT u.Id, r.Id, 0
FROM Users u CROSS JOIN Roles r
WHERE u.Email = 'manager@example.com' AND r.Name = 'Manager'
  AND NOT EXISTS (
      SELECT 1 FROM UserRoles ur WHERE ur.UserId = u.Id AND ur.RoleId = r.Id
  );
```

Sign in on the management page after assigning the role to obtain a fresh token.

## API

Movies, cinemas, categories and actors support GET and POST at `/api/{resource}`, and GET, PUT and DELETE at `/api/{resource}/{id}`. Resource names are plural. Writes require a Bearer token with the Manager or Admin role.

Movie requests include cinemaId, categoryId and an optional actorIds array. Edit a movie to update its cast. Cinemas and categories with linked movies cannot be deleted until those movies are reassigned or removed. Deleting an actor removes its cast links.
