using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddHttpClient<SupabaseClient>();

// ─────────────────────────────────────────────
// 1. JWT CONFIGURATION (inside builder.Services)
// ─────────────────────────────────────────────
var jwt = builder.Configuration.GetSection("Jwt");
var jwtSecret = jwt["Secret"] ?? throw new InvalidOperationException("Jwt:Secret not configured.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"] ?? "slageng-api",
            ValidAudience = jwt["Audience"] ?? "slageng-admin",
            IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(jwtSecret))
        };
    });

builder.Services.AddAuthorization();

// Register the auth service
builder.Services.AddScoped<AuthService>();

// ─────────────────────────────────────────────
// 2. BUILD THE APP + MIDDLEWARE
// ─────────────────────────────────────────────
// Console.WriteLine("HASH: " + BCrypt.Net.BCrypt.HashPassword("khomotso"));
var app = builder.Build();

app.UseCors();
app.UseAuthentication();   // must be BEFORE UseAuthorization
app.UseAuthorization();

// ─────────────────────────────────────────────
// 3. PUBLIC ROUTES
// ─────────────────────────────────────────────
app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "backend" }));

app.MapGet("/api/tables", async ([FromServices] SupabaseClient supabaseClient, CancellationToken ct) =>
{
    var tables = await supabaseClient.GetAsync<VipTable>(
        "rest/v1/tables?select=*&active=eq.true&order=id.asc", ct);
    return Results.Ok(tables);
});

app.MapGet("/api/bookings", async (
    [FromServices] SupabaseClient supabaseClient,
    CancellationToken ct) =>
{
    var bookings = await supabaseClient.GetAsync<Booking>(
        "rest/v1/bookings?select=*&order=created_at.desc", ct);
    return Results.Ok(bookings);
});

app.MapPost("/api/bookings", async (
    [FromBody] BookingRequest bookingRequest,
    [FromServices] SupabaseClient supabaseClient,
    CancellationToken ct) =>
{
    // Validation
    if (string.IsNullOrWhiteSpace(bookingRequest.Name))
        return Results.BadRequest(new { error = "Name is required." });

    if (string.IsNullOrWhiteSpace(bookingRequest.Phone) || bookingRequest.Phone.Length < 10)
        return Results.BadRequest(new { error = "Phone number must be at least 10 digits long." });

    if (bookingRequest.TableId <= 0)
        return Results.BadRequest(new { error = "Please select a table." });

    if (bookingRequest.BookingDate == default)
        return Results.BadRequest(new { error = "Please select a booking date." });

    var bookingInsert = new BookingInsert
    {
        TableId = bookingRequest.TableId,
        Name = bookingRequest.Name,
        Phone = bookingRequest.Phone,
        BookingDate = DateOnly.FromDateTime(bookingRequest.BookingDate)
    };

    try
    {
        var booking = await supabaseClient.PostAsync<BookingInsert, Booking>(
            "rest/v1/bookings", bookingInsert, ct);
        return Results.Created($"/api/bookings/{booking?.Id}", booking);
    }
    catch (BookingConflictException)
    {
        return Results.Conflict(new
        {
            error = "The selected table is already booked for the chosen date. Please choose another date or table."
        });
    }
});

// ─────────────────────────────────────────────
// 4. AUTH ROUTES
// ─────────────────────────────────────────────
app.MapPost("/api/auth/login", async (
    [FromBody] LoginRequest request,
    [FromServices] AuthService auth,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
        return Results.BadRequest(new { error = "Username and password are required." });

    var result = await auth.LoginAsync(request, ct);
    if (result == null)
        return Results.Unauthorized();

    return Results.Ok(result);
});

app.MapGet("/api/auth/me", [Microsoft.AspNetCore.Authorization.Authorize] (HttpContext ctx) =>
{
    return Results.Ok(new
    {
        username = ctx.User.Identity?.Name,
        role = ctx.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value
    });
});
// ─────────────────────────────────────────────
// ADMIN: Confirm a booking
// ─────────────────────────────────────────────
app.MapPatch("/api/admin/bookings/{id:guid}/confirm", async (
    Guid id,
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    try
    {
        var updated = await db.PatchAsync<object, Booking>(
            $"rest/v1/bookings?id=eq.{id}",
            new { status = "confirmed" },
            ct);

        if (updated == null)
            return Results.NotFound(new { error = "Booking not found." });

        return Results.Ok(updated);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
})
.RequireAuthorization();   // 👈 only logged-in staff

// ─────────────────────────────────────────────
// ADMIN: Cancel a booking
// ─────────────────────────────────────────────
app.MapPatch("/api/admin/bookings/{id:guid}/cancel", async (
    Guid id,
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    try
    {
        var updated = await db.PatchAsync<object, Booking>(
            $"rest/v1/bookings?id=eq.{id}",
            new { status = "cancelled" },
            ct);

        if (updated == null)
            return Results.NotFound(new { error = "Booking not found." });

        return Results.Ok(updated);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
})
.RequireAuthorization();
// ─────────────────────────────────────────────
// ADMIN: List all tables (including inactive)
// ─────────────────────────────────────────────
app.MapGet("/api/admin/tables", async (
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    var tables = await db.GetAsync<VipTable>(
        "rest/v1/tables?select=*&order=id.asc", ct);
    return Results.Ok(tables);
})
.RequireAuthorization();

// ─────────────────────────────────────────────
// ADMIN: Create a new table
// ─────────────────────────────────────────────
app.MapPost("/api/admin/tables", async (
    [FromBody] VipTableCreate request,
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    if (string.IsNullOrWhiteSpace(request.Name))
        return Results.BadRequest(new { error = "Table name is required." });

    if (request.Capacity <= 0)
        return Results.BadRequest(new { error = "Capacity must be greater than 0." });

    try
    {
        var created = await db.PostAsync<VipTableCreate, VipTable>(
            "rest/v1/tables", request, ct);

        if (created == null)
            return Results.Problem("Insert failed.");

        return Results.Created($"/api/admin/tables/{created.Id}", created);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
})
.RequireAuthorization();

// ─────────────────────────────────────────────
// ADMIN: Soft-delete a table
// ─────────────────────────────────────────────
app.MapPatch("/api/admin/tables/{id:long}/deactivate", async (
    long id,
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    try
    {
        var updated = await db.PatchAsync<object, VipTable>(
            $"rest/v1/tables?id=eq.{id}",
            new { active = false },
            ct);

        if (updated == null)
            return Results.NotFound(new { error = "Table not found." });

        return Results.Ok(updated);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
})
.RequireAuthorization();

// ─────────────────────────────────────────────
// ADMIN: Reactivate a table (undo soft delete)
// ─────────────────────────────────────────────
app.MapPatch("/api/admin/tables/{id:long}/activate", async (
    long id,
    [FromServices] SupabaseClient db,
    CancellationToken ct) =>
{
    try
    {
        var updated = await db.PatchAsync<object, VipTable>(
            $"rest/v1/tables?id=eq.{id}",
            new { active = true },
            ct);

        if (updated == null)
            return Results.NotFound(new { error = "Table not found." });

        return Results.Ok(updated);
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
})
.RequireAuthorization();
app.Run();