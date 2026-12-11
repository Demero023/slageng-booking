# Slageng Booking System

Starter project for a simple accommodation booking request site.

## Project layout

- `backend/` — ASP.NET Core API
- `frontend/` — static booking page and admin dashboard

## Requirements

- .NET 10.0 SDK
- A static file server for the frontend (for example, VS Code Live Server)

## Run the API

```sh
cd backend
dotnet run
```

The API exposes `GET /api/health` and `GET /api/bookings`. The booking form and admin page expect the API at `http://localhost:5000`; update `API_BASE_URL` in `frontend/js/api.js` if your local API uses another address.

## Supabase configuration

Copy `backend/appsettings.example.json` to `backend/appsettings.Development.json` and enter your project URL and anon key. The development settings file is ignored by Git.

The current API endpoints are placeholders. Persisting booking requests and protecting admin access still need to be implemented.

## Known issues (deferred)

- [ ] **DB-level uniqueness not enforced via PostgREST.** Direct SQL blocks duplicates correctly, but inserts through the REST API currently succeed. Mitigation: add server-side pre-insert check in `POST /api/bookings`. Long-term: recreate the unique constraint as a unique index + reload PostgREST schema cache.
