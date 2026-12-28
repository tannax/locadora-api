# Locadora API

Requer .NET 10 SDK.

    export ASPNETCORE_ENVIRONMENT=Development
    export SENHA_INICIAL="troque-esta-senha"
    dotnet run --urls http://localhost:5000

Usuarios: administrador, atendente, tecnico. Abra http://localhost:5000/swagger

Testes: `dotnet test testes`
