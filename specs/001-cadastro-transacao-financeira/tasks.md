# Tasks: Cadastro de transações financeiras

**Input**: Documentos de desenho em `/specs/001-cadastro-transacao-financeira/`

**Pré-requisitos**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/openapi.yaml` e `quickstart.md`.

**Stack**: C# 15 / .NET 11 (`net11.0`), ASP.NET Core 11, EF Core 11 / SQL Server, xUnit.net v3.

**Regra de execução**: A constituição tem precedência. Todo teste automatizado de regra de negócio deve ser escrito antes do código de produção correspondente. Para esta funcionalidade, todas as tarefas de escrita de testes ficam antes das tarefas de implementação. Scaffolding de solução, projetos vazios e infraestrutura exclusiva de teste pode ser feito antes; não pode conter comportamento de negócio.

## Formato

`- [ ] T### [P?] [US#?] Descrição com caminho do arquivo`

- **[P]**: tarefa pode ser executada em paralelo com as demais marcadas [P] na mesma etapa, pois trabalha em arquivos distintos e não depende de tarefa pendente.
- **[US#]**: história do usuário atendida; não usar rótulo em Setup ou tarefas Foundational.

## Phase 1: Setup

**Objetivo**: Criar solução e projetos vazios; nenhuma regra de negócio é implementada nesta fase.

- [X] T001 [P] Criar a solução `FinanceNow.sln` na raiz do repositório.
- [X] T002 [P] Criar o projeto Domain em `Src/FinanceNow.Domain/FinanceNow.Domain.csproj`.
- [X] T003 [P] Criar o projeto Application em `Src/FinanceNow.Application/FinanceNow.Application.csproj`.
- [X] T004 [P] Criar o projeto Infrastructure em `Src/FinanceNow.Infrastructure/FinanceNow.Infrastructure.csproj`.
- [X] T005 [P] Criar o projeto ASP.NET Core API em `Src/FinanceNow.Api/FinanceNow.Api.csproj`.
- [X] T006 [P] Criar o projeto de testes unitários xUnit.net v3 em `Tests/FinanceNow.UnitTests/FinanceNow.UnitTests.csproj`.
- [X] T007 [P] Criar o projeto de testes HTTP/integrados xUnit.net v3 em `Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj`.
- [X] T008 [P] Configurar `net11.0`, nullable reference types, implicit usings e referências entre os projetos; adicionar EF Core SQL Server/Design 11.x, xUnit.net v3 com Microsoft Testing Platform no `dotnet test` do SDK .NET 11, manter o adapter Visual Studio/Test SDK para descoberta em IDE e adicionar `Microsoft.AspNetCore.Mvc.Testing` 11.x nos projetos correspondentes.
- [X] T009 Adicionar os seis projetos de `Src/FinanceNow.*` e `Tests/FinanceNow.*` à solução `FinanceNow.sln`.
- [X] T010 Criar apenas o bootstrap vazio de `Program.cs`, `FinanceNowApiFactory.cs` e `SqlServerDatabaseFixture.cs`; configurar `WebApplicationFactory`, a connection string `ConnectionStrings__FinanceNowTests` e isolamento de dados, sem endpoints ou comportamento de negócio.

---

## Phase 2: Test-First Gate

**Objetivo**: Escrever e revisar a cobertura automatizada de todas as regras antes de iniciar qualquer implementação de comportamento.

**Gate obrigatório**: T018 confirma que todos os requisitos FR-001–FR-012 e critérios SC-001–SC-005 estão cobertos. Nenhuma tarefa de implementação pode começar antes de T018.

- [X] T011 [P] [US1] Escrever testes unitários em `Tests/FinanceNow.UnitTests/Domain/Transactions/FinancialTransactionTests.cs` para descrição ausente/vazia/branca, valor positivo, zero/negativo, máximo aceito e overflow de `decimal(18,2)`, mais de duas casas sem arredondamento, data, tipo inválido (incluindo valor de enum fora dos permitidos) e categoria cujo tipo não seja `Receita`/`Despesa` ou não corresponda à transação.
- [X] T012 [P] [US1] Escrever testes do caso de uso em `Tests/FinanceNow.UnitTests/Application/Transactions/CreateFinancialTransactionHandlerTests.cs` para categoria ausente/inexistente, tipo incompatível e garantia de que toda validação falha antes de chamar persistência.
- [X] T013 [P] Escrever testes SQL Server em `Tests/FinanceNow.Api.IntegrationTests/Persistence/FinanceNowPersistenceModelTests.cs` como casos independentes: `CategoryTypeRestriction` rejeita `Category.Type` fora de `Receita`/`Despesa`; `DefaultCategoriesSeedAndIdempotence` verifica as oito categorias após reaplicar migrations; `FinancialTransactionAmountMapping` verifica `Amount` como `decimal(18,2)` e suas restrições/FKs; `NoUserOwnership` confirma a ausência de campos/relações de conta ou usuário.
- [X] T014 [P] [US1] Escrever testes HTTP em `Tests/FinanceNow.Api.IntegrationTests/Transactions/CreateTransactionTests.cs` para criação de receita e despesa, persistência, HTTP 201, Location consultável por GET, resposta com exatamente `id`, `descricao`, `valor`, `tipo`, `dataVencimento` e `categoria` (que contém exatamente `id`, `descricao` e `tipo`), e GET de ID inexistente retornando HTTP 404/ProblemDetails.
- [X] T015 [P] [US1] Escrever testes HTTP em `Tests/FinanceNow.Api.IntegrationTests/Transactions/CreateTransactionValidationTests.cs` para descrição ausente/vazia/branca; valor ausente/não numérico/zero/negativo/acima de `9999999999999999.99`/com mais de duas casas; data ausente, inexistente e 29/02 em ano comum; tipo ausente/inválido; categoria ausente/vazia/branca/não numérica/inexistente/incompatível. Cada caso deve retornar 400/ProblemDetails e não persistir dados.
- [X] T016 [P] [US2] Escrever testes SQL Server/API em `Tests/FinanceNow.Api.IntegrationTests/Categories/ListCategoriesTests.cs` para as oito categorias exatas, seus tipos, catálogo compartilhado e ausência de duplicatas ao reaplicar migrations.
- [X] T017 [P] [US3] Escrever teste HTTP de falha inesperada em `Tests/FinanceNow.Api.IntegrationTests/Errors/UnexpectedErrorTests.cs`; simular falha de persistência e verificar status apropriado/ProblemDetails genérico, sem exception, stack trace, consulta, credencial ou dado sensível.
- [X] T018 Revisar os testes T011–T017 contra cada FR e SC da matriz de cobertura em `plan.md`. Somente depois de todos os testes estarem escritos, criar as superfícies vazias necessárias para compilá-los (tipos, assinaturas de handlers, `FinanceNowDbContext` sem mapeamentos, migration vazia e host sem endpoints de negócio); executar os testes e registrar falhas de comportamento/assertivas, não falhas de compilação. Não adicionar validações, mapeamentos, seeds, endpoints ou tratamento de exceção nesta tarefa.

---

## Phase 3: Foundational Implementation

**Objetivo**: Implementar tipos e persistência compartilhados somente depois de concluído o Test-First Gate.

**Depends on**: T001–T018.

- [X] T019 Executar T011 e confirmar falha esperada; depois implementar `TransactionType` com somente `Receita` e `Despesa` e as invariantes de `Category` em `Src/FinanceNow.Domain/`.
- [X] T020 Executar somente o teste de restrição de `Category.Type` de T013, confirmar falha esperada; depois mapear categorias em `FinanceNowDbContext` em `Src/FinanceNow.Infrastructure/Persistence/FinanceNowDbContext.cs`, restringir o tipo a `Receita`/`Despesa`, criar índice único em `(Type, Description)` e configurar EF Core `UseCompatibilityLevel(150)` para SQL Server 2019.
- [X] T021 Executar T012, confirmar a falha esperada e então implementar `ICategoryRepository` e `CategoryRepository` nas camadas Application e Infrastructure.
- [X] T022 Executar somente o teste de seed/idempotência de T013, confirmar falha esperada; depois inserir via `HasData` as oito categorias padrão com IDs estáveis e criar a migration em `Src/FinanceNow.Infrastructure/Persistence/Migrations/`.
- [X] T023 Configurar registro de dependências e connection string `ConnectionStrings__FinanceNow` em `Src/FinanceNow.Infrastructure/DependencyInjection.cs` e no bootstrap `Src/FinanceNow.Api/Program.cs`; manter a composição sujeita aos testes de integração já escritos.

---

## Phase 4: User Story 1 - Registrar uma receita ou despesa (Priority: P1) 🎯 MVP

**Goal**: Cadastrar e consultar transação válida com categoria compatível, persistir e devolver 201 com Location.

**Depends on**: T019–T023; T011–T015 foram escritos antes da implementação.

- [X] T024 [US1] Executar os testes T011–T015 antes de cada fatia de implementação e registrar a falha esperada pelo comportamento ausente.
- [X] T025 [US1] Executar T011 e confirmar falha esperada; depois implementar as invariantes de `FinancialTransaction` em `Src/FinanceNow.Domain/Transactions/FinancialTransaction.cs`: descrição não branca, valor BRL positivo na faixa `decimal(18,2)` e escala até centavos sem arredondamento, data civil válida, tipo permitido e categoria do mesmo tipo.
- [X] T026 [US1] Executar T012 e confirmar falha esperada; depois definir `ITransactionRepository` em `Src/FinanceNow.Application/Abstractions/ITransactionRepository.cs` e implementar os handlers de criação e consulta em `Src/FinanceNow.Application/Transactions/`; validar tudo antes de persistir uma vez.
- [X] T027 [US1] Executar os testes de mapeamento de transação de T013 e confirmar falha esperada; depois mapear `FinancialTransaction` em `FinanceNowDbContext`: `Id` `bigint`, `Description` `nvarchar(max)` obrigatório, `Amount` `decimal(18,2)` com restrição positiva, `DueDate` `date`, `CategoryId` FK obrigatória e tipo restrito; criar migration e testar aplicação em SQL Server.
- [X] T028 [US1] Executar T014–T015 e confirmar falha esperada; depois criar DTOs `CreateTransactionRequest.cs` e `TransactionResponse.cs` em `Src/FinanceNow.Api/Contracts/Transactions/`; aceitar apenas os campos do contrato público, sem dados de persistência ou conta.
- [X] T029 [US1] Executar T014–T015 e confirmar falha esperada; depois implementar POST e GET por ID em `Src/FinanceNow.Api/Controllers/TransactionsController.cs`; delegar à Application, retornar 400/ProblemDetails em validação e 201 com Location para o recurso criado.
- [X] T030 [US1] Executar T011–T015 e confirmar que os testes unitários e HTTP passam, incluindo limites monetários, fronteiras de data e ausência de persistência parcial.

---

## Phase 5: User Story 2 - Usar categorias padrão do sistema (Priority: P1)

**Goal**: Permitir ao consumidor descobrir as oito categorias padrão e seus tipos antes de cadastrar.

**Depends on**: T016 foi escrito antes do seed e dos endpoints.

- [X] T031 [US2] Executar T016 e confirmar falha esperada; depois implementar `ListCategoriesQueryHandler` em `Src/FinanceNow.Application/Categories/ListCategoriesQueryHandler.cs`, com ordenação determinística.
- [X] T032 [US2] Executar T016 e confirmar falha esperada; depois criar `CategoryResponse` em `Src/FinanceNow.Api/Contracts/Categories/CategoryResponse.cs` com somente ID, descrição e tipo públicos.
- [X] T033 [US2] Executar T016 e confirmar falha esperada; depois implementar `GET /api/categorias` em `Src/FinanceNow.Api/Controllers/CategoriesController.cs`, delegar à Application e documentar resposta 200/OpenAPI.
- [X] T034 [US2] Executar T016 e confirmar exatamente oito categorias, tipos corretos e ausência de duplicatas após reaplicar migrations.

---

## Phase 6: User Story 3 - Receber retorno seguro em caso de falha (Priority: P2)

**Goal**: Responder com erro apropriado e genérico em falha inesperada, sem detalhes internos ou sensíveis.

**Depends on**: T017 foi escrito antes do handler de exceção.

- [X] T035 [US3] Executar T017 e confirmar a falha esperada antes de implementar tratamento específico.
- [X] T036 [US3] Implementar `SafeExceptionHandler` em `Src/FinanceNow.Api/Errors/SafeExceptionHandler.cs` e registrá-lo em `Program.cs`; retornar ProblemDetails genérico e manter detalhes técnicos somente nos logs do servidor.
- [X] T037 [US3] Executar T017 e confirmar que falhas inesperadas não expõem dados internos.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Objetivo**: Alinhar OpenAPI, guia executável e suíte completa às regras constitucionais.

- [X] T038 Alinhar metadados OpenAPI gerados aos contratos em `contracts/openapi.yaml`, incluindo 201/Location, 400/ProblemDetails, 404 e erro genérico.
- [X] T039 Executar os cenários de `quickstart.md` contra SQL Server e atualizar o guia se comandos, IDs ou respostas reais divergirem.
- [X] T040 Executar `dotnet test FinanceNow.sln` e revisar a cobertura dos FRs, os limites de camada, DTOs públicos, migrations, e o histórico de testes antes do código de produção.

## Dependencies & Execution Order

- **Setup (T001–T010)**: scaffolding e infraestrutura de teste podem preceder testes; não implementar regras de domínio ou endpoints nesta fase.
- **Test-First Gate (T011–T018)**: todos os testes automatizados são escritos e revisados antes de qualquer implementação de comportamento. O gate bloqueia T019 em diante.
- **Foundation (T019–T023)**: criar tipos, persistência e catálogo; T013 deve preceder T022, incluindo observação da falha esperada.
- **US1 (T024–T030)**: testes T011–T015 precedem as implementações correspondentes; manter ciclo falha → implementação mínima → testes verdes.
- **US2 (T031–T034)**: teste T016 precede seed e endpoint de listagem; a consulta do catálogo pode avançar depois da persistência.
- **US3 (T035–T037)**: teste T017 precede o handler de falhas inesperadas.
- **Polish (T038–T040)**: executar após as histórias; a suíte completa e a auditoria constitucional são o gate de conclusão.

## Implementation Strategy

### MVP

Completar Setup e Test-First Gate. Em seguida implementar Foundation e US1/US2 para permitir que o consumidor descubra categorias e registre transações sem IDs hardcoded. Concluir US3 antes de disponibilizar a API.

### Ciclo obrigatório para cada regra

1. Escrever e revisar o teste automatizado antes do comportamento de produção.
2. Executar o teste e confirmar a falha esperada quando a fatia estiver compilável.
3. Implementar o comportamento mínimo na camada correta.
4. Executar testes direcionados e a suíte afetada até ficarem verdes; não remover casos de fronteira.

## Notes

- Princípios I–V da `constitution.md` têm precedência; nenhum plano ou tarefa autoriza exceção.
- Testes unitários não dependem do banco. Testes de persistência/integrados usam SQL Server de teste, não EF InMemory/SQLite para substituir o provider de produção.
- Aplicar migrations antes de iniciar a API; inspecionar e testar migrations; não usar `EnsureCreated` junto com migrations.
- A seleção de versão segue o pedido `net11.0`; manter .NET SDK, ASP.NET Core, EF Core e `Microsoft.AspNetCore.Mvc.Testing` em versões compatíveis 11.x.
- Não criar autenticação, propriedade por usuário, categorias personalizadas, alteração ou exclusão de transações.
