# Quickstart: Cadastro de transações financeiras

Este guia será executável depois que os projetos e a migration inicial forem implementados.

## Pré-requisitos

- .NET 11 SDK.
- SQL Server 2019+ disponível localmente ou em ambiente de desenvolvimento/teste.
- Ferramenta `dotnet-ef` 11.x, alinhada ao EF Core do projeto.
- `ConnectionStrings__FinanceNow` configurada fora do repositório. Não gravar credenciais no controle de versão.

Para desenvolvimento Windows com LocalDB, uma connection string de desenvolvimento pode ser definida assim:

```powershell
$env:ConnectionStrings__FinanceNow = 'Server=(localdb)\MSSQLLocalDB;Database=FinanceNow;Trusted_Connection=True;TrustServerCertificate=True'
```

## Restaurar, migrar e iniciar

Na raiz da solução:

```powershell
dotnet restore FinanceNow.sln
dotnet tool restore
dotnet ef database update --project Src/FinanceNow.Infrastructure --startup-project Src/FinanceNow.Api --context FinanceNowDbContext
dotnet run --project Src/FinanceNow.Api --urls http://localhost:5000
```

A migration cria o schema e disponibiliza as oito categorias antes de aceitar o primeiro cadastro. Para implantação, aplicar script revisável ou migration bundle antes de iniciar a API; não executar `EnsureCreated` junto com migrations.

## Validar catálogo, criação e Location

Em outro terminal PowerShell:

```powershell
$baseUrl = 'http://localhost:5000'
$categorias = Invoke-RestMethod -Uri "$baseUrl/api/categorias"
$categoriaReceita = $categorias | Where-Object { $_.tipo -eq 'receita' } | Select-Object -First 1

$payload = @{
    descricao = 'Salário de novembro'
    valor = 5000.00
    tipo = 'receita'
    dataVencimento = '2026-11-30'
    categoriaId = $categoriaReceita.id
} | ConvertTo-Json

$criada = Invoke-WebRequest -Method Post -Uri "$baseUrl/api/transacoes" -ContentType 'application/json' -Body $payload
$criada.StatusCode       # esperado: 201
$criada.Headers.Location # esperado: URI de /api/transacoes/{id}
Invoke-RestMethod -Uri $criada.Headers.Location # esperado: a transação criada
```

## Validar rejeições

Enviar casos independentes com descrição em branco, valor zero, negativo, acima do máximo `9999999999999999.99` ou com três casas, data de calendário inválida, tipo diferente de `receita`/`despesa`, categoria ausente/inexistente ou categoria de tipo incompatível. Cada resposta deve ser HTTP 400 em `application/problem+json`, e a consulta não deve encontrar uma transação criada por aquela tentativa.

Uma falha inesperada simulada em teste deve retornar status 500 com ProblemDetails genérico, sem exception, stack trace, SQL, credenciais ou detalhes internos.

## Testes automatizados

```powershell
dotnet test FinanceNow.sln
```

O `global.json` seleciona o Microsoft Testing Platform usado pelo `dotnet test` do SDK .NET 11.

Os testes unitários não dependem do banco. Os testes de integração usam uma base SQL Server de teste separada, configurada por `ConnectionStrings__FinanceNowTests`; eles aplicam migrations, isolam dados entre execuções e validam o provider SQL Server real.
