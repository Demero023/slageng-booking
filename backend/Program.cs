using backend.Models;
using backend.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy => policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());    
});

builder.Services.AddHttpClient<SupabaseClient>();

var app = builder.Build();
app.UseCors();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "backend" }));

app.MapGet("/api/tables", async (SupabaseClient supabaseClient, CancellationToken ct) =>
{
    var tables = await supabaseClient.GetAsync<VipTable>("rest/v1/tables?select=*&order=id.asc", ct);
    return Results.Ok(tables);
});
app.Run();