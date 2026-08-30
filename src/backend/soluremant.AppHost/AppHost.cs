var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres", port: 5432)
    .WithDataVolume()
    .AddDatabase("postgresdb", "soluremant");

var keycloak = builder.AddContainer("keycloak", "quay.io/keycloak/keycloak:26.4")
    .WithArgs("start-dev", "--import-realm")
    .WithEnvironment("KEYCLOAK_ADMIN", "admin")
    .WithEnvironment("KEYCLOAK_ADMIN_PASSWORD", "admin")
    .WithEnvironment("KC_HTTP_PORT", "8080")
    .WithBindMount("../../../../infrastructure/keycloak", "/opt/keycloak/data/import", isReadOnly: true)
    .WithHttpEndpoint(port: 8080, targetPort: 8080, name: "http");

var api = builder.AddProject<Projects.soluremant_Api>("api")
    .WithReference(postgres)
    .WaitFor(postgres)
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__Authority", "http://localhost:8080/realms/soluremant")
    .WithEnvironment("Authentication__Audience", "soluremant-api")
    .WithEnvironment("Authentication__Mode", "DevelopmentBypass")
    .WithEnvironment("Database__AutoMigrate", "true")
    .WithEnvironment("Database__SeedDevelopmentData", "true");

builder.AddNpmApp("web", "../../../../src/frontend/soluremant-web", "dev")
    .WithReference(api)
    .WaitFor(api)
    .WithEnvironment("VITE_API_BASE_URL", "http://localhost:5000")
    .WithEnvironment("VITE_AUTH_MODE", "development")
    .WithEnvironment("BROWSER", "none")
    .WithHttpEndpoint(port: 5173, targetPort: 5173, env: "PORT");

builder.Build().Run();
