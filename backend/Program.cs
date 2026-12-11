using backend.Models;
using backend.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());    
});

builder.Services.AddHttpClient<SupabaseClient>();

var app = builder.Build();
app.UseCors();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "backend" }));

app.MapGet("/api/tables", async ([FromServices]SupabaseClient supabaseClient, CancellationToken ct) =>
{
    var tables = await supabaseClient.GetAsync<VipTable>("rest/v1/tables?select=*&order=id.asc", ct);
    return Results.Ok(tables);
});

app.MapPost("/api/bookings", async (
   [FromBody] BookingRequest bookingRequest,
    [FromServices] SupabaseClient supabaseClient,
    CancellationToken ct) =>
{
    //Validation
    if(string.IsNullOrWhiteSpace(bookingRequest.Name))
    {
        return Results.BadRequest(new { error = "Name is required." });
    }

    if(bookingRequest.Phone.Length < 10)
    {
        return Results.BadRequest(new { error = "Phone number must be at least 10 digits long ." });
    }

    if(bookingRequest.TableId < 0)
    {
        return Results.BadRequest(new { error = "Please select a table" });
    }

    if(bookingRequest.BookingDate == default)
    {
        return Results.BadRequest(new { error = "Please select a booking date" });
    }

    //Insert booking into Supabase
    try
    {
        var bookingInsert = new BookingInsert
        {
            TableId = bookingRequest.TableId,
            Name = bookingRequest.Name,
            Phone = bookingRequest.Phone,
            BookingDate = DateOnly.FromDateTime(bookingRequest.BookingDate)
        };
        return Results.Created($"/api/bookings/{bookingInsert?.TableId}", bookingInsert);
    } catch (BookingConflictException)
    {
        return Results.Conflict(new { error = "The selected table is already booked for the chosen date. Please choose another date or table." });
    }
});
app.Run();