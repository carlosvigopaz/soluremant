var builder = DistributedApplication.CreateBuilder(args);
var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", ".."));
var keycloakImportPath = Path.Combine(repoRoot, "infrastructure", "keycloak");
var keycloakDataPath = Path.Combine(repoRoot, "secrets", "keycloak-dev-data");
var frontendPath = Path.Combine(repoRoot, "src", "frontend", "soluremant-web");
var configureKeycloakScript = Path.Combine(repoRoot, "scripts", "configure-keycloak-dev-auth.ps1");
var useKeycloakAuth = string.Equals(
    Environment.GetEnvironmentVariable("SOLUREMANT_USE_KEYCLOAK_AUTH"),
    "true",
    StringComparison.OrdinalIgnoreCase);

Directory.CreateDirectory(keycloakDataPath);

var postgres = builder.AddPostgres("postgres", port: 5432)
    .WithDataVolume()
    .AddDatabase("postgresdb", "soluremant");

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak:26.4")
    .WithArgs("start-dev", "--import-realm")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithEnvironment("KC_HTTP_PORT", "8080")
    .WithBindMount(keycloakDataPath, "/opt/keycloak/data")
    .WithBindMount(keycloakImportPath, "/opt/keycloak/data/import", isReadOnly: true)
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http");

if (useKeycloakAuth)
{
    builder.AddExecutable("keycloak-config", "powershell", repoRoot, "-ExecutionPolicy", "Bypass", "-File", configureKeycloakScript)
        .WaitFor(keycloak);
}

var api = builder.AddProject<Projects.soluremant_Api>("api")
    .WithReference(postgres)
    .WaitFor(postgres)
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", "http://localhost:8080/realms/soluremant")
    .WithEnvironment("Authentication__Audience", "soluremant-api")
    .WithEnvironment("Authentication__Mode", useKeycloakAuth ? "Keycloak" : "DevelopmentBypass")
    .WithEnvironment("Database__AutoMigrate", "true")
    .WithEnvironment("Database__SeedDevelopmentData", "true")
    .WithHttpEndpoint(port: 5286, env: "ASPNETCORE_HTTP_PORTS");

builder.AddExecutable("web", "cmd.exe", frontendPath, "/c", "npm", "run", "dev", "--", "--host", "127.0.0.1", "--port", "%PORT%", "--strictPort")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_BASE_URL", "https://localhost:7118")
    .WithEnvironment("VITE_AUTH_MODE", useKeycloakAuth ? "keycloak" : "development")
    .WithEnvironment("VITE_KEYCLOAK_URL", "http://localhost:8080")
    .WithEnvironment("VITE_KEYCLOAK_REALM", "soluremant")
    .WithEnvironment("VITE_KEYCLOAK_CLIENT_ID", "soluremant-web")
    .WithEnvironment("BROWSER", "none")
    .WithHttpEndpoint(port: 5173, env: "PORT");

builder.Build().Run();
