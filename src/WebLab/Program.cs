using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Keep credentials in environment variables or a local secret store, never in source control.
var password = builder.Configuration["LAB_DB_PASSWORD"];
if (string.IsNullOrWhiteSpace(password))
{
    throw new InvalidOperationException(
        "Set LAB_DB_PASSWORD to the lab database password before starting the application.");
}

var connectionString = new NpgsqlConnectionStringBuilder
{
    Host = builder.Configuration["LAB_DB_HOST"] ?? "127.0.0.1",
    Port = int.TryParse(builder.Configuration["LAB_DB_PORT"], out var port) ? port : 5432,
    Database = builder.Configuration["LAB_DB_NAME"] ?? "nienluan_lab",
    Username = builder.Configuration["LAB_DB_USER"] ?? "lab_app",
    Password = password,
    Timeout = 5,
    CommandTimeout = 5
}.ConnectionString;

var dataSource = NpgsqlDataSource.Create(connectionString);
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapGet("/api/health/db", async (CancellationToken cancellationToken) =>
{
    try
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null
            ? Results.Ok(new { status = "ok", database = "connected" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (NpgsqlException)
    {
        // Do not expose connection details or database errors to clients.
        return Results.Problem(
            title: "Database unavailable",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.MapGet("/api/products", async (CancellationToken cancellationToken) =>
{
    var products = new List<Product>();
    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var command = new NpgsqlCommand(
        "SELECT id, name, price FROM products ORDER BY id", connection);
    await using var reader = await command.ExecuteReaderAsync(cancellationToken);

    while (await reader.ReadAsync(cancellationToken))
    {
        products.Add(new Product(
            reader.GetInt32(0),
            reader.GetString(1),
            reader.GetDecimal(2)));
    }

    return Results.Ok(products);
});

app.MapGet("/api/products/{id:int}", async (int id, CancellationToken cancellationToken) =>
{
    if (id <= 0)
    {
        return Results.BadRequest(new { message = "Product ID must be a positive integer." });
    }

    await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
    await using var command = new NpgsqlCommand(
        "SELECT id, name, price FROM products WHERE id = $1", connection);
    command.Parameters.AddWithValue(id);

    await using var reader = await command.ExecuteReaderAsync(cancellationToken);
    if (!await reader.ReadAsync(cancellationToken))
    {
        return Results.NotFound(new { message = "Product not found." });
    }

    return Results.Ok(new Product(
        reader.GetInt32(0),
        reader.GetString(1),
        reader.GetDecimal(2)));
});

app.Run();

internal sealed record Product(int Id, string Name, decimal Price);
