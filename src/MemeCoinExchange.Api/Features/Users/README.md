# Users

Users, and the user switcher cookie that picks which one a request acts as. There is no login.

- **Owns:** the `users` table (`User`, mapped by `UserConfiguration`).
- **Endpoints** (`UsersEndpoints`, under `/api/users`):
  - `GET /api/users`: every User, with whether they are an Admin, for the switcher.
  - `GET /api/users/current`: the User this request acts as. With no cookie or an unknown one, @alice.
  - `PUT /api/users/current` `{ handle }`: act as that User from now on, by setting the `HttpOnly`
    `current-user` cookie. An unknown handle is a 404 "User not found"
    ProblemDetails, and leaves the cookie alone.
- **Public façade:** `User`, and `UserService` (`ListAsync`, `FindAsync`, `GetCurrentAsync`,
  `SwitchToAsync`, `CreateAsync` for the seed and tests). Everything else is `internal`.
- **Web app:** `web/app/features/users`: the `UserSwitcher` in the header, and the `switch-user` route
  whose `clientAction` calls `PUT /api/users/current`.
- **Depends on:** `Core` only.
