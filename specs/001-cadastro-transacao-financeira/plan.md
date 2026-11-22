# Implementation Plan: Cadastro de transações financeiras

**Branch**: `001-cadastro-transacao-financeira` | **Date**: 2026-11-12 | **Spec**: [spec.md](spec.md)

**Input**: Especificação em `specs/001-cadastro-transacao-financeira/spec.md` e escolhas informadas: C#/.NET 11, API REST com ASP.NET Core, EF Core com SQL Server e testes com xUnit. A constituição prevalece em caso de conflito e toda regra de negócio terá testes automatizados escritos antes do código de produção correspondente.

## Summary

Criar uma API REST para listar as categorias padrão e cadastrar e consultar transações financeiras. A solução será nova, organizada segundo os limites Clean Architecture da constituição: endpoints ASP.NET Core delegam à camada Application; Domain contém as regras de transação e categoria; Infrastructure implementa persistência EF Core/SQL Server. Uma migration inicial disponibiliza o catálogo único de oito categorias. O cadastro aceita somente BRL, valores positivos do tipo `decimal(18,2)` e categoria compatível, persiste a transação e retorna HTTP 201 com Location para a consulta do recurso. O desenvolvimento seguirá test-first: os testes automatizados para todas as regras serão escritos antes da implementação do comportamento de produção.

## Technical Context

**Language/Version**: C# 15 em .NET 11 (`net11.0`). C# 15 é a versão padrão para esse target. .NET 11 é STS, com suporte até 14 de novembro de 2028.

**Primary Dependencies**: ASP.NET Core 11 Controllers e OpenAPI; EF Core 11 com `Microsoft.EntityFrameworkCore.SqlServer` na linha `11.0.x`; xUnit.net v3 executado pelo Microsoft Testing Platform (MTP) do SDK .NET 11, mantendo `xunit.runner.visualstudio` e `Microsoft.NET.Test.Sdk` para descoberta em IDEs compatíveis; `Microsoft.AspNetCore.Mvc.Testing` 11.x para testes HTTP.

**Storage**: SQL Server 2019 ou posterior, acessado pela camada Infrastructure por meio do EF Core e de migrations. Configurar o nível de compatibilidade do provider para 150 ao usar SQL Server 2019, pois o EF Core 11 usa 160 como padrão.

**Testing**: xUnit.net v3, compatível com `net11.0`, selecionando `Microsoft.Testing.Platform` em `global.json`, como exigido pelo fluxo atual de `dotnet test` no SDK .NET 11; testes unitários de regras de domínio e aplicação; testes de integração HTTP com `WebApplicationFactory` e uma base SQL Server isolada para validar o provider real. Todos os testes de regra serão escritos antes do código de produção; para cada fatia, confirmar primeiro a falha esperada, depois implementar e obter resultado verde.

**Target Platform**: Serviço HTTP executado em qualquer host Windows ou Linux suportado pelo .NET 11; o ambiente específico é uma decisão de implantação, não uma restrição da funcionalidade.

**Project Type**: Serviço web/API REST.

**Performance Goals**: A funcionalidade não define metas numéricas de latência, vazão ou disponibilidade; não introduzir um SLO específico neste plano.

**Constraints**: Clean Architecture e dependência da Application por abstrações; contratos HTTP em DTOs; erros de validação em HTTP 400/ProblemDetails; falhas inesperadas sem detalhes internos; aplicação de usuário único; catálogo padrão compartilhado; valores apenas em BRL e com até duas casas decimais; escopo funcional limitado a cadastro e às consultas necessárias para selecionar categoria e resolver Location.

**Scale/Scope**: Um contexto de usuário único, oito categorias de sistema e uma operação principal de cadastro. Não há requisito de volume de dados ou concorrência definido.

## Constitution Check

### Gate inicial

| Princípio | Aplicação neste plano | Resultado |
|---|---|---|
| I. Limites de Clean Architecture | API chama casos de uso da Application; Domain não referencia camadas externas; EF Core fica em Infrastructure. | PASS |
| II. Direção das dependências | Application depende de uma abstração de persistência; Infrastructure implementa e registra a abstração. | PASS |
| III. Contratos HTTP estáveis | Requests/responses usam DTOs; criação retorna 201/Location; validação retorna 400/ProblemDetails; falhas inesperadas são sanitizadas. | PASS |
| IV. Testes de regras de negócio | Cada FR e caso de borda tem teste automatizado mapeado; a fase de testes precede toda implementação de comportamento e os testes verificam falha antes do código correspondente. | PASS |
| V. SOLID e Clean Code | Responsabilidades ficam separadas por camada, sem abstrações adicionais sem necessidade. | PASS |

Não há violações ou decisões pendentes que bloqueiem a fase de pesquisa.

### Fluxo obrigatório test-first

1. Depois do scaffolding de solução e dos projetos de teste, escrever os testes automatizados que cobrem todas as regras de negócio da especificação.
2. Manter o teste de seed/idempotência antes da implementação do catálogo padrão, e os testes de domínio, aplicação, persistência, HTTP e falhas antes dos respectivos comportamentos de produção.
3. Após escrever todos os testes, criar somente stubs compiláveis sem comportamento para permitir executá-los; confirmar falhas de asserção antes de implementar cada regra. Uma falha de compilação não conta como teste red.
4. Implementar o mínimo necessário e executar novamente os testes; nenhum stub pode conter validação, mapeamento, seed, endpoint ou tratamento de exceções.
5. Nenhuma tarefa de implementação pode ser antecipada em relação aos testes que cobrem seu comportamento. Scaffolding de projetos e superfícies vazias posteriores à escrita dos testes não contam como implementação de regra de negócio.

## Project Structure

### Documentation (this feature)

```text
specs/001-cadastro-transacao-financeira/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── openapi.yaml
└── tasks.md                  # criado por $speckit-tasks
```

### Source Code (repository root)

```text
FinanceNow.sln
Src/
├── FinanceNow.Api/
│   ├── Contracts/
│   ├── Controllers/
│   └── Program.cs
├── FinanceNow.Application/
│   ├── Abstractions/
│   └── Transactions/
├── FinanceNow.Domain/
│   ├── Categories/
│   └── Transactions/
└── FinanceNow.Infrastructure/
    ├── DependencyInjection.cs
    └── Persistence/
        ├── FinanceNowDbContext.cs
        └── Migrations/
Tests/
├── FinanceNow.UnitTests/
└── FinanceNow.Api.IntegrationTests/
```

**Structure Decision**: O diretório `Src/` já existe, mas não contém projetos .NET; a solução e os projetos serão criados como uma API nova com quatro projetos de produção. `FinanceNow.Api` será o ponto de composição e publicação OpenAPI; `FinanceNow.Application` define o caso de uso e a abstração de persistência; `FinanceNow.Domain` mantém as entidades e regras; `FinanceNow.Infrastructure` contém o contexto EF Core, provider SQL Server, migrations e dados padrão. Os testes unitários e de integração ficam em projetos distintos. A API usará controllers finos, sem acesso direto ao `DbContext`; cada ação delega a um caso de uso da Application.

## Constitution Check (post-design)

| Gate | Verificação do desenho | Resultado |
|---|---|---|
| Direção das dependências | API → Application; Infrastructure → abstrações da Application e entidades Domain; Domain não depende de outras camadas. | PASS |
| Contratos públicos | OpenAPI descreve DTOs; nenhuma entidade EF Core é exposta. | PASS |
| Status e erros | Contrato documenta 201/Location, 400/ProblemDetails, 404 na consulta ausente e 500 genérico. | PASS |
| Regras de negócio | A matriz de cobertura abaixo associa todas as FRs a testes automatizados; tarefas de teste vêm antes das implementações cobertas. | PASS |
| Complexidade | Quatro projetos de produção correspondem aos limites já exigidos pela constituição; sem violação ou camada adicional injustificada. | PASS |

### Matriz de cobertura automatizada

| Requisito | Cobertura automatizada planejada |
|---|---|
| FR-001 | Integração HTTP: cadastro válido de receita e despesa e confirmação da persistência. |
| FR-002 | Testes de domínio e HTTP: descrição ausente, vazia e composta apenas por espaços. |
| FR-003 | Testes de domínio, HTTP e persistência: valores ausente, inválido, zero, negativo, precisão excedente, máximo aceito e overflow de `decimal(18,2)`; sem arredondamento. |
| FR-004 | Testes de domínio e HTTP: data ausente e datas de calendário inválidas, incluindo ano bissexto. |
| FR-005 | Testes de domínio e HTTP: tipo ausente ou fora de receita/despesa. |
| FR-006 | Testes de domínio, persistência e HTTP: rejeitar tipo de categoria fora de `Receita`/`Despesa`, categoria ausente/vazia/branca/inexistente e incompatível; rejeição sem persistência. |
| FR-007 | Teste SQL Server: conjunto exato de oito categorias, tipos corretos e ausência de duplicatas após reaplicar migrations. |
| FR-008 | Integração HTTP: 201, Location válido e GET do recurso criado; GET de ID inexistente retorna 404/ProblemDetails conforme contrato. |
| FR-009 | Integração HTTP: cada entrada inválida retorna 400/ProblemDetails e não persiste transação. |
| FR-010 | Integração HTTP: falha simulada retorna erro genérico sem exception, stack trace ou dados sensíveis. |
| FR-011 | Testes de contrato HTTP: comparar a lista exata de propriedades públicas da transação e categoria com o OpenAPI, sem campos extras nem propriedades internas de persistência. |
| FR-012 | Testes do modelo SQL e de contrato HTTP: nenhuma associação a conta/usuário é criada ou exposta. |

## Complexity Tracking

Nenhuma violação constitucional foi identificada; não há exceções a justificar.
