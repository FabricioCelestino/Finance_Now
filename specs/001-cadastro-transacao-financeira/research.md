# Research: Cadastro de transações financeiras

## Decisões

### .NET 11 e EF Core 11

- **Decisão**: usar `net11.0`, C# 15, ASP.NET Core 11 e EF Core 11 com `Microsoft.EntityFrameworkCore.SqlServer` 11.0.x; manter todos os pacotes Microsoft.EntityFrameworkCore na mesma linha principal e de patch.
- **Racional**: .NET 11.0.0 foi lançado em 10 de novembro de 2026 como STS e recebe suporte até 14 de novembro de 2028. A escolha corresponde à versão solicitada; ela não estende a data de suporte em relação ao .NET 10 LTS, que tem a mesma data de encerramento. O pacote estável EF Core SQL Server 11.0.0 está publicado e tem target `net11.0`.
- **Alternativas consideradas**: .NET 10/EF Core 10 oferece trilha LTS; foi mantido como alternativa, mas descartado porque a versão solicitada é .NET 11. Versões 8/9 foram descartadas por não corresponderem à escolha informada.
- **Referências**: [política de suporte do .NET](https://dotnet.microsoft.com/en-us/platform/support/policy), [novidades do C# 15](https://learn.microsoft.com/en-us/dotnet/csharp/whats-new), [pacote EF Core SQL Server 11.0.0](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore.SqlServer/11.0.0), [novidades do ASP.NET Core 11](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11?view=aspnetcore-11.0).

### ASP.NET Core e estilo REST

- **Decisão**: usar controllers ASP.NET Core 11, com DTOs separados e ações finas que delegam à Application.
- **Racional**: a superfície REST é pequena, mas o contrato exige que erros de binding/validação retornem HTTP 400 de forma consistente. `[ApiController]` fornece esse comportamento por padrão e `CreatedAtAction` cria a resposta 201 com Location apontando para a rota de consulta. ProblemDetails e middleware de exceção mantêm falhas inesperadas genéricas, com detalhes técnicos apenas em logs do servidor.
- **Alternativas consideradas**: Minimal APIs, recomendadas pela documentação ASP.NET Core para a maioria dos novos projetos. São viáveis, mas a validação de atributos precisa ser conectada explicitamente e seu tratamento de erros de binding exige configuração cuidadosa para preservar 400/ProblemDetails; controllers simplificam a garantia do contrato deste recurso.
- **OpenAPI**: documentar e gerar metadados dos endpoints; manter o contrato publicado alinhado ao arquivo `contracts/openapi.yaml`.
- **Referências**: [web APIs com controllers](https://learn.microsoft.com/en-us/aspnet/core/web-api?view=aspnetcore-11.0), [tratamento de erros em APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api?view=aspnetcore-11.0), [retornos de API e CreatedAtAction](https://learn.microsoft.com/en-us/aspnet/core/web-api/action-return-types?view=aspnetcore-11.0), [OpenAPI no ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/openapi/overview?view=aspnetcore-11.0), [notas de versão do ASP.NET Core 11](https://learn.microsoft.com/en-us/aspnet/core/release-notes/aspnetcore-11?view=aspnetcore-11.0).

### Persistência e catálogo padrão

- **Decisão**: usar `Microsoft.EntityFrameworkCore.SqlServer` 11.x e migrations para criar tabelas e disponibilizar, como dados estáticos gerenciados pelo modelo, as oito categorias iniciais.
- **Racional**: as categorias são fixas, determinísticas e globais, logo `HasData` com chaves estáveis é adequado. Uma migration aplicada antes de abrir o serviço garante que o catálogo já exista antes do primeiro cadastro. Um índice único em tipo e descrição protege a ausência de duplicatas. SQL Server 2019 será a versão mínima planejada. Como EF Core 11 usa nível de compatibilidade SQL Server 160 por padrão, configurar explicitamente 150 para SQL Server 2019, evitando SQL incompatível com essa versão.
- **Alternativas consideradas**: `UseSeeding`/`UseAsyncSeeding` são recomendados para inicialização geral e protegidos por lock de migration; não foram escolhidos para estes oito valores estáticos. Inicialização ad hoc em cada request foi descartada por misturar ciclo de vida da base ao caso de uso e por introduzir concorrência.
- **Implantação**: migrations ficam no controle de versão e devem ser inspecionadas e testadas antes de receber tráfego. A implantação pode usar script SQL revisável ou migration bundle; a identidade da aplicação em runtime não precisa de permissão de alteração de schema.
- **Referências**: [provider SQL Server do EF Core](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/), [alteração de compatibilidade padrão no EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes), [seeding e dados gerenciados pelo modelo](https://learn.microsoft.com/en-us/ef/core/modeling/data-seeding), [aplicação de migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying), [índices EF Core](https://learn.microsoft.com/en-us/ef/core/modeling/indexes).

### Valores monetários e vencimento

- **Decisão**: representar valores em C# como `decimal`, persistir como SQL Server `decimal(18,2)` e validar escala máxima de duas casas na camada de aplicação; representar vencimento como `DateOnly` e coluna `date`.
- **Racional**: o contrato aceita somente BRL e rejeita valores com mais de duas casas; decimal evita aritmética binária aproximada, e date/DateOnly representa a data civil sem horário ou fuso. A regra de precisão precisa ser validada antes de persistir, pois EF Core não valida precisão/escala no cliente antes de enviar o valor ao provider.
- **Limite técnico**: `decimal(18,2)` também define um máximo representável na base. A especificação não define um teto de negócio; este limite técnico deve ser mencionado nos testes de persistência e revisto se a regra de negócio exigir valores maiores.
- **Referências**: [precisão e escala de propriedades EF Core](https://learn.microsoft.com/en-us/ef/core/modeling/entity-properties), [mapeamentos de tipos do provider SQL Server](https://learn.microsoft.com/en-us/ef/core/providers/sql-server/).

### Testes

- **Decisão**: usar xUnit.net v3 com o Microsoft Testing Platform (MTP) selecionado em `global.json` para o SDK .NET 11; manter `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` como referências de compatibilidade para descoberta em IDEs. Separar testes unitários dos testes de integração e usar SQL Server no caminho crítico. Escrever primeiro os testes para todas as regras; implementar comportamento de produção somente depois de os testes correspondentes existirem e demonstrarem a falha esperada.
- **Racional**: a documentação do xUnit v3 declara suporte a .NET 8 ou posterior, portanto `net11.0` está coberto. Regras puras de domínio/aplicação podem ser exercitadas sem iniciar o host; `WebApplicationFactory` cobre roteamento, serialização, status, headers, ProblemDetails e persistência ponta a ponta. Os testes de banco devem usar SQL Server, o provider de produção; SQLite/InMemory podem divergir em collation, tradução LINQ, transações e recursos SQL Server.
- **Isolamento**: usar base de teste dedicada e dados isolados por fixture/teste; não compartilhar estado mutável entre testes paralelos. LocalDB no Windows ou SQL Server em container são opções para o ambiente de desenvolvimento/CI.
- **Cobertura obrigatória**: testes unitários e HTTP para todos os casos de descrição, enumeração, valores e fronteiras de `decimal(18,2)`, datas, categorias, compatibilidade e rejeição sem gravação; teste SQL Server para catálogo/idempotência; integração para 201/Location/GET, ProblemDetails, ausência de dados internos e ausência de associação a contas. A matriz completa está em `plan.md` e as tarefas devem ordenar os testes antes de qualquer implementação coberta.
- **Referências**: [xUnit.net v3 com Microsoft Testing Platform](https://xunit.net/docs/getting-started/v3/microsoft-testing-platform), [`dotnet test` e seleção do runner](https://learn.microsoft.com/dotnet/core/tools/dotnet-test), [testes de integração ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests), [estratégia de testes EF Core](https://learn.microsoft.com/en-us/ef/core/testing/choosing-a-testing-strategy), [testes com o banco de produção](https://learn.microsoft.com/en-us/ef/core/testing/testing-with-the-database).

## Decisões de contrato

- Usar rotas e campos em português, seguindo a especificação e a terminologia existente do produto: `/api/categorias`, `/api/transacoes`, `descricao`, `valor`, `tipo`, `dataVencimento` e `categoriaId`.
- Os valores wire de `tipo` são `receita` e `despesa`. Os nomes das categorias permanecem exatamente como especificados, com acentos.
- `GET /api/categorias` permite que um consumidor descubra os IDs do catálogo antes de criar uma transação. `GET /api/transacoes/{id}` é o recurso apontado pelo Location da criação.
- O serviço é de usuário único; nenhum endpoint de autenticação ou propriedade por usuário será criado nesta funcionalidade.

## Contexto sem requisito quantitativo

A especificação não estabelece metas numéricas de latência, disponibilidade, vazão ou volume. O desenho mantém uma operação CRUD simples e não introduz um requisito de capacidade não solicitado. Nenhuma dependência externa além de SQL Server é necessária.
