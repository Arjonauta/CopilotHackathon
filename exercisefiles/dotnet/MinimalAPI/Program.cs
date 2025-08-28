using System.Text.Json;
using System.Diagnostics;

var builder = WebApplication.CreateBuilder(args);

/// <summary>
/// Configura los servicios necesarios para la API Minimal.
/// </summary>
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();

var app = builder.Build();

/// <summary>
/// Configura Swagger en entorno de desarrollo.
/// </summary>
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// ======================= MÉTODOS AUXILIARES =======================

/// <summary>
/// Valida un DNI español comprobando que la letra sea correcta.
/// </summary>
/// <param name="dni">DNI a validar</param>
/// <returns>"valid" si la letra es correcta, "invalid" en caso contrario</returns>
static string ValidateSpanishDni(string dni)
{
    if (string.IsNullOrWhiteSpace(dni) || dni.Length < 2)
        return "invalid";

    string dniNumbers = dni[..^1];
    char dniLetter = char.ToUpper(dni[^1]);
    if (!int.TryParse(dniNumbers, out int number))
        return "invalid";

    string letters = "TRWAGMYFPDXBNJZSQVHLCKE";
    char correctLetter = letters[number % 23];
    return dniLetter == correctLetter ? "valid" : "invalid";
}

/// <summary>
/// Busca un color en el archivo colors.json y devuelve su código RGBA y HEX.
/// </summary>
/// <param name="color">Nombre del color</param>
/// <param name="jsonPath">Ruta al archivo colors.json</param>
/// <returns>Tupla con el array RGBA y el string HEX, o null si no se encuentra</returns>
static async Task<(int[]? rgba, string? hex)> GetColorCodeAsync(string color, string jsonPath)
{
    if (!File.Exists(jsonPath))
        return (null, null);

    using var stream = File.OpenRead(jsonPath);
    var colors = await JsonSerializer.DeserializeAsync<List<Color>>(stream);
    var found = colors?.FirstOrDefault(c =>
        string.Equals(c.Name, color, StringComparison.OrdinalIgnoreCase));

    return found is null ? (null, null) : (found.Code.RGBA, found.Code.HEX);
}

// ======================= ENDPOINTS =======================

/// <summary>
/// Endpoint raíz. Devuelve "Hello World!".
/// </summary>
app.MapGet("/", () => "Hello World!");

/// <summary>
/// Calcula los días entre dos fechas.
/// </summary>
/// <param name="date1">Primera fecha</param>
/// <param name="date2">Segunda fecha</param>
/// <returns>Número absoluto de días entre ambas fechas</returns>
app.MapGet("/DaysBetweenDates", (DateTime date1, DateTime date2) =>
{
    var daysBetween = (date2 - date1).TotalDays;
    return Results.Ok(new { DaysBetween = Math.Abs(daysBetween) });
});

/// <summary>
/// Valida un DNI español recibido por querystring.
/// </summary>
/// <param name="dni">DNI a validar</param>
/// <returns>"valid" o "invalid"</returns>
app.MapGet("/validatespanishdni", (string dni) =>
    Results.Ok(ValidateSpanishDni(dni))
);

/// <summary>
/// Devuelve el código RGBA y HEX de un color buscado en colors.json.
/// </summary>
/// <param name="color">Nombre del color</param>
/// <returns>Objeto con los campos rgba y hex, o 404 si no se encuentra</returns>
app.MapGet("/returncolorcode", async (string color) =>
{
    var jsonPath = Path.Combine(AppContext.BaseDirectory, "colors.json");
    var (rgba, hex) = await GetColorCodeAsync(color, jsonPath);
    if (rgba is null || hex is null)
        return Results.NotFound("Color not found");
    return Results.Ok(new { rgba, hex });
});

/// <summary>
/// Devuelve un chiste aleatorio usando una API pública.
/// </summary>
app.MapGet("/tellmeajoke", async (IHttpClientFactory httpClientFactory) =>
{
    var httpClient = httpClientFactory.CreateClient();
    var response = await httpClient.GetAsync("https://official-joke-api.appspot.com/random_joke");
    if (!response.IsSuccessStatusCode)
        return Results.Problem("Could not retrieve a joke at this time.");

    using var contentStream = await response.Content.ReadAsStreamAsync();
    using var jsonDoc = await JsonDocument.ParseAsync(contentStream);
    var setup = jsonDoc.RootElement.GetProperty("setup").GetString();
    var punchline = jsonDoc.RootElement.GetProperty("punchline").GetString();

    return Results.Ok(new { joke = $"{setup} {punchline}" });
});

/// <summary>
/// Parsea una URL recibida por querystring y devuelve sus partes.
/// </summary>
/// <param name="someurl">URL a parsear</param>
/// <returns>Objeto con protocolo, host, puerto, path, querystring, hash y host parseado</returns>
app.MapGet("/parseurl", (string someurl) =>
{
    if (string.IsNullOrWhiteSpace(someurl))
        return Results.BadRequest("Parameter 'someurl' is required.");

    if (!Uri.TryCreate(someurl, UriKind.Absolute, out var uri))
        return Results.BadRequest("Invalid URL format.");

    return Results.Ok(new
    {
        protocol = uri.Scheme,
        host = uri.Host,
        port = uri.IsDefaultPort ? (int?)null : uri.Port,
        path = uri.AbsolutePath,
        querystring = uri.Query,
        hash = uri.Fragment,
        parsedHost = uri.Host
    });
});

/// <summary>
/// Devuelve el consumo de memoria del proceso en GB, redondeado a 2 decimales.
/// </summary>
app.MapGet("/calculatememoryconsumption", () =>
{
    var process = Process.GetCurrentProcess();
    double memoryInGB = process.WorkingSet64 / 1024.0 / 1024.0 / 1024.0;                
    double rounded = Math.Round(memoryInGB, 2);
    return Results.Ok(new { memoryGB = rounded });
});

app.Run();

/// <summary>
/// Clase parcial Program necesaria para exponer el entry point de la aplicación MinimalAPI.
/// Permite el acceso desde proyectos de test como MinimalAPI.Tests.
/// </summary>
public partial class Program
{ }
