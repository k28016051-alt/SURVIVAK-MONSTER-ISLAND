using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    // The API container is intentionally reachable only from the private Compose network behind Caddy.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 10,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
var app = builder.Build();
app.UseForwardedHeaders();
app.UseRateLimiter();
var secret = Environment.GetEnvironmentVariable("SURVIVAK_TOKEN_SECRET");
if (string.IsNullOrWhiteSpace(secret) || Encoding.UTF8.GetByteCount(secret) < 32)
    throw new InvalidOperationException("Set SURVIVAK_TOKEN_SECRET to a random secret of at least 32 UTF-8 bytes.");

var dataDirectory = Environment.GetEnvironmentVariable("SURVIVAK_DATA_DIR") ?? "/data";
Directory.CreateDirectory(dataDirectory);
var usersPath = Path.Combine(dataDirectory, "users.json");
var gate = new SemaphoreSlim(1, 1);
var users = await LoadUsersAsync();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "survivak-auth" }));

app.MapPost("/auth/register", async (AuthRequest request) =>
{
    var validation = ValidateRequest(request);
    if (validation is not null) return (IResult)Results.BadRequest(new { error = validation });
    await gate.WaitAsync();
    try
    {
        if (users.Any(x => string.Equals(x.UserName, request.UserName.Trim(), StringComparison.OrdinalIgnoreCase)))
            return (IResult)Results.Conflict(new { error = "Username is already registered." });
        var user = new UserRecord
        {
            AccountId = Guid.NewGuid().ToString("N"),
            UserName = request.UserName.Trim(),
            DisplayName = CleanDisplayName(request.DisplayName, request.UserName),
            Salt = RandomNumberGenerator.GetBytes(16),
            PasswordHash = Array.Empty<byte>()
        };
        user.PasswordHash = HashPassword(request.Password, user.Salt);
        users.Add(user);
        await SaveUsersAsync();
        return (IResult)Results.Ok(new { token = IssueToken(user), accountId = user.AccountId, displayName = user.DisplayName });
    }
    finally { gate.Release(); }
}).RequireRateLimiting("auth");

app.MapPost("/auth/login", async (AuthRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrEmpty(request.Password))
        return (IResult)Results.BadRequest(new { error = "Username and password are required." });
    await gate.WaitAsync();
    try
    {
        var user = users.FirstOrDefault(x => string.Equals(x.UserName, request.UserName.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user is null || !CryptographicOperations.FixedTimeEquals(HashPassword(request.Password, user.Salt), user.PasswordHash))
            return (IResult)Results.Unauthorized();
        return (IResult)Results.Ok(new { token = IssueToken(user), accountId = user.AccountId, displayName = user.DisplayName });
    }
    finally { gate.Release(); }
}).RequireRateLimiting("auth");

app.MapPost("/auth/verify", (VerifyRequest request) =>
{
    if (string.IsNullOrWhiteSpace(request.Token) || request.Token.Length > 4096)
        return (IResult)Results.Unauthorized();
    var parts = request.Token.Split('.');
    if (parts.Length != 2) return (IResult)Results.Unauthorized();
    try
    {
        byte[] supplied = FromBase64Url(parts[1]);
        byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret!), Encoding.UTF8.GetBytes(parts[0]));
        if (supplied.Length != expected.Length || !CryptographicOperations.FixedTimeEquals(supplied, expected))
            return (IResult)Results.Unauthorized();
        using var document = JsonDocument.Parse(FromBase64Url(parts[0]));
        var root = document.RootElement;
        var accountId = root.TryGetProperty("sub", out var sub) ? sub.GetString() : null;
        var displayName = root.TryGetProperty("name", out var name) ? name.GetString() : null;
        var expiry = root.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out var value) ? value : 0L;
        if (string.IsNullOrWhiteSpace(accountId) || string.IsNullOrWhiteSpace(displayName) ||
            expiry <= DateTimeOffset.UtcNow.ToUnixTimeSeconds())
            return (IResult)Results.Unauthorized();
        return (IResult)Results.Ok(new { accountId, displayName });
    }
    catch (Exception) { return (IResult)Results.Unauthorized(); }
}).RequireRateLimiting("auth");

byte[] FromBase64Url(string value)
{
    var normalized = value.Replace('-', '+').Replace('_', '/');
    normalized = normalized.PadRight(normalized.Length + (4 - normalized.Length % 4) % 4, '=');
    return Convert.FromBase64String(normalized);
}

app.Run();

string? ValidateRequest(AuthRequest request)
{
    if (string.IsNullOrWhiteSpace(request.UserName) || request.UserName.Trim().Length < 3 || request.UserName.Trim().Length > 24)
        return "Username must contain 3 to 24 characters.";
    if (request.Password is null || request.Password.Length < 10 || request.Password.Length > 128)
        return "Password must contain 10 to 128 characters.";
    return null;
}

string CleanDisplayName(string? displayName, string userName)
{
    var value = string.IsNullOrWhiteSpace(displayName) ? userName.Trim() : displayName.Trim();
    return new string(value.Where(c => !char.IsControl(c)).Take(24).ToArray());
}

byte[] HashPassword(string password, byte[] salt) =>
    Rfc2898DeriveBytes.Pbkdf2(password, salt, 210_000, HashAlgorithmName.SHA256, 32);

string IssueToken(UserRecord user)
{
    var payload = JsonSerializer.SerializeToUtf8Bytes(new
    {
        sub = user.AccountId,
        name = user.DisplayName,
        exp = DateTimeOffset.UtcNow.AddHours(2).ToUnixTimeSeconds()
    });
    var encoded = Base64Url(payload);
    var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret!), Encoding.UTF8.GetBytes(encoded));
    return encoded + "." + Base64Url(signature);
}

string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

async Task<List<UserRecord>> LoadUsersAsync()
{
    if (!File.Exists(usersPath)) return new List<UserRecord>();
    await using var stream = File.OpenRead(usersPath);
    return await JsonSerializer.DeserializeAsync<List<UserRecord>>(stream) ?? new List<UserRecord>();
}

async Task SaveUsersAsync()
{
    var temp = usersPath + ".tmp";
    await using (var stream = File.Create(temp))
        await JsonSerializer.SerializeAsync(stream, users);
    File.Move(temp, usersPath, true);
}

record AuthRequest(string UserName, string Password, string? DisplayName);
record VerifyRequest(string Token);
sealed class UserRecord
{
    public string AccountId { get; set; } = "";
    public string UserName { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public byte[] Salt { get; set; } = Array.Empty<byte>();
    public byte[] PasswordHash { get; set; } = Array.Empty<byte>();
}
