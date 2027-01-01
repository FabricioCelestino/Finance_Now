# Implementation Plan: Emissão de token JWT Bearer

**Feature**: `004-emitir-jwt-bearer` | **Branch Git**: `main` | **Date**: 2026-12-23 | **Spec**: [spec.md](spec.md)

**Input** — Emissão interna de JWT Bearer, pacote `Microsoft.AspNetCore.Authentication.JwtBearer` e TDD com testes em falha antes da implementação.

## Summary

O FinanceNow emitirá uma credencial de acesso com validade fixa de **30 minutos** para uma única conta já confirmada por um fluxo interno. Cada emissão terá um `jti` exclusivo. O emissor não consulta o cadastro. Se a chave estiver ausente ou inválida, a aplicação continua em funcionamento, registra um aviso seguro na inicialização e interrompe apenas a emissão.

A entrega termina no resultado interno. Permanecem fora do escopo login, senhas, emissão no cadastro, rotas públicas de token, renovação, revogação e mudanças de acesso a categorias ou transações. A [especificação 004](spec.md) tem precedência sobre o rascunho 003.

## Technical Context

| Área | Decisão de planejamento |
| --- | --- |
| Linguagem e runtime | C# em `net11.0`, tipos anuláveis habilitados e avisos tratados como erros. O `global.json` seleciona a banda 11.0.100 com `latestPatch`. SDK local verificado em 11.0.101. |
| Tipo e plataforma | Capacidade interna da API ASP.NET Core 11.0.1. Desenvolvimento em Windows e execução compatível com o contêiner Linux da API. |
| Dependências | Infrastructure usa `Microsoft.IdentityModel.JsonWebTokens` 8.19.2 para emitir e alinha `Microsoft.IdentityModel.Protocols.OpenIdConnect` em 8.19.2. O projeto de integração usa `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.1 para validar. Ver [grafo e justificativa](research.md#2-versões-e-dependências). |
| Armazenamento | Nenhuma tabela, migração ou gravação de token. SQL Server continua necessário para as operações existentes e seus testes de integração. |
| Testes | xUnit v3 4.0.4, Microsoft.Testing.Platform e `Microsoft.AspNetCore.Mvc.Testing` 11.0.1. Relógio controlado, chaves efêmeras de teste e prova de interoperabilidade pelo handler real. |
| Desempenho e escala | Uma assinatura por emissão aceita. Nenhuma consulta de conta, gravação ou chamada de rede durante a emissão. Solicitações concorrentes para uma ou mais contas, sem meta artificial de latência ou vazão. |
| Restrições | Sem login ou origem confiável real nesta entrega. O fluxo de confirmação será simulado nos testes. Assinatura RS256, chave privada externa, prazo fixo e nenhuma tolerância além do vencimento. |

## Constitution Check

A [constituição v1.0.0](../../.specify/memory/constitution.md) prevalece sobre este plano. As verificações anteriores à pesquisa e posteriores ao desenho passaram sem exceções. A verificação da implementação ocorrerá durante o desenvolvimento.

| Princípio | Antes da fase 0 | Após a fase 1 |
| --- | --- | --- |
| I. Limites de arquitetura | Atende. Caso de uso na Application e domínio intacto. | Atende. A API faz a composição. O handler decide e usa abstrações. Controllers não acessam persistência ou chaves. |
| II. Direção das dependências | Atende. A Application declara as portas. | Atende. A Application continua referenciando somente Domain. Infrastructure implementa e registra os adaptadores. JwtBearer fica no consumidor de teste. |
| III. Contratos estáveis | Atende. Nenhuma entidade ou rota nova exposta. | Atende. O [contrato interno](contracts/emissao-jwt.md) não introduz respostas HTTP. Manter OpenAPI, códigos vigentes e HTTP 400 com ProblemDetails em validações. |
| IV. Testes automatizados | Atende. Testes antes da funcionalidade. | Atende. A matriz cobre FR-001 a FR-008 e SC-001 a SC-005 com sucesso, recusa, fronteiras, concorrência, falhas e regressão. |
| V. SOLID e Clean Code | Atende. Separar confirmação, política e assinatura. | Atende. Dependências explícitas, tempo controlável e um adaptador de assinatura. Sem novo projeto, repositório ou middleware global. |

## Project Structure

### Documentation (this feature)

| Artefato | Responsabilidade |
| --- | --- |
| [spec.md](spec.md) e [checklists/requirements.md](checklists/requirements.md) | Requisitos da 004 e as três decisões confirmadas. |
| [plan.md](plan.md) | Limites, composição, TDD e evidência de cobertura. |
| [research.md](research.md) | Fase 0. Referências, alternativas e escolhas técnicas. |
| [data-model.md](data-model.md) | Fase 1. Identidade, dados transitórios, prazos e estados. |
| [contracts/emissao-jwt.md](contracts/emissao-jwt.md) | Fase 1. Operação interna, perfil do JWT, configuração e verificação de interoperabilidade. |
| [quickstart.md](quickstart.md) | Fase 1. Execução local do vermelho até a regressão completa. |

### Source Code (repository root)

Caminhos previstos para a implementação. O planejamento não cria esses tipos.

```text
Src/
├── FinanceNow.Application/
│   ├── Abstractions/
│   │   ├── IConfirmedIdentitySource.cs
│   │   └── IAccessTokenSigner.cs
│   └── Tokens/
│       ├── IdentityConfirmation.cs
│       ├── AccessTokenData.cs
│       ├── IssueAccessTokenHandler.cs
│       └── IssueAccessTokenResult.cs
├── FinanceNow.Infrastructure/
│   ├── FinanceNow.Infrastructure.csproj
│   ├── DependencyInjection.cs
│   └── Tokens/
│       ├── UnconfirmedIdentitySource.cs
│       └── JwtAccessTokenSigner.cs
└── FinanceNow.Api/
    └── Program.cs
Tests/
├── FinanceNow.UnitTests/Application/Tokens/
│   └── IssueAccessTokenHandlerTests.cs
└── FinanceNow.Api.IntegrationTests/
    ├── FinanceNow.Api.IntegrationTests.csproj
    └── Tokens/
        ├── JwtStartupTests.cs
        ├── JwtIssuanceTests.cs
        ├── JwtBearerCompatibilityTests.cs
        └── JwtAvailabilityTests.cs
```

**Structure Decision** — Reutilizar a organização de [handlers da Application](../../Src/FinanceNow.Application/Users/RegisterUserHandler.cs), o ponto de [composição da API](../../Src/FinanceNow.Api/Program.cs) e o [registro dos adaptadores](../../Src/FinanceNow.Infrastructure/DependencyInjection.cs). As duas camadas internas permanecem livres de ASP.NET Core, EF, IdentityModel e configuração de chaves.

## Desenho do fluxo interno

1. **Composição do host.** Registrar o handler e a fonte de confirmação por escopo, o relógio padrão `TimeProvider.System` e o assinador singleton descartável. Usar `AddInfrastructure(IConfiguration)` para compor os adaptadores. Preservar `AddFinanceNowInfrastructure(string)` e os requisitos atuais da conexão SQL. A inicialização tolerante a falhas se aplica à emissão de tokens.
2. **Inicialização.** Após `builder.Build()` e antes de `app.Run()`, inicializar explicitamente o assinador pelo ponto de composição, com a configuração final do host. Não criar outro provedor de serviços. A construção valida os três parâmetros do [contrato](contracts/emissao-jwt.md), tenta importar a chave e produz um único aviso seguro se indisponível. Não usar validação de opções que aborte o host. Após corrigir as configurações, reiniciar para recarregar.
3. **Confiança.** Até a existência de um fluxo autorizado, a fonte padrão recusa a emissão. Substituí-la apenas nos testes. O handler não aceita ID externo, e-mail, senha, sinalizador de confiança ou prazo. Ele distingue identidade única confirmada de ausência e conflito, antes de tentar assinar. A indisponibilidade posterior do cadastro não invalida uma confirmação já recebida.
4. **Emissão.** Preparar dados imutáveis a partir da identidade confirmada, de uma leitura UTC com precisão de segundo e de um novo `jti`. Fixar o fim em 1.800 segundos. A Infrastructure aplica emissor, destinatário e assinatura. Devolver somente uma das alternativas `Issued`, `Denied` ou `Unavailable`. Usar o mesmo instante de expiração no resultado e no token.
5. **Concorrência e segurança.** Criar um descritor por emissão. Não compartilhar dados de contas entre escopos. Proteger o uso concorrente do recurso RSA compartilhado, limitar a sincronização à assinatura e liberar a chave ao encerrar o host. Descartar material temporário de importação. Tratar falhas esperadas de configuração e assinatura sem repassar mensagens internas ou serializar opções, credenciais e objetos de resultado. Nenhuma chave de contingência.
6. **Compatibilidade.** No teste, obter o token do handler da Application pelo contêiner da fábrica e validá-lo em um provedor isolado com JwtBearer. A verificação usa a chave pública, valores esperados independentes e um contexto novo por tentativa. Exigir o intervalo `[nbf, exp)` e testar a igualdade no vencimento. Manter inalteradas as rotas, as permissões e a documentação pública.

## Ordem de implementação em TDD

**A implementação da funcionalidade só começa depois de escrever a suíte e observar o vermelho.** Registrar em cada rodada o comando, o teste, o comportamento esperado e o observado, sem incluir segredos.

1. **Linha de base e RED inicial.** Executar os dois projetos existentes. Escrever e rodar primeiro `JwtStartupTests` contra o host atual, sem tocar em produção. Esperar falha pela ausência do aviso de chave ausente ou inválida. O host deve iniciar sem precisar abrir o banco.
2. **RED da suíte.** Escrever os testes da matriz inteira. Preparar a dependência de teste de JwtBearer. Se o compilador exigir tipos ainda ausentes, só depois de escrever os testes declarar o mínimo necessário para expressar os contratos, sem implementar regras. Executar os testes e documentar as falhas de comportamento. Compilação quebrada, filtro vazio e erro de ambiente não são evidências válidas.
3. **GREEN incremental.** Cumprido o RED, implementar primeiro a política de identidade e tempo da Application. Em seguida, implementar a assinatura e a configuração da Infrastructure e compor o host. Repetir a execução focada em cada etapa. Onde uma falha anterior mascarar outra, observar a asserção específica em vermelho antes de implementar a regra seguinte. Preservar as asserções de segurança e prazo.
4. **REFACTOR e regressão.** Remover duplicação em montagem de cenários e configuração, revisar isolamento, descarte de chaves e mensagens seguras. Reexecutar os dois projetos completos. Verificar as dependências restauradas e confirmar que não houve alteração de contratos públicos nem de banco. Usar os comandos do [guia](quickstart.md).

## Matriz de cobertura

| Regras e resultados | Teste previsto | Evidência necessária |
| --- | --- | --- |
| FR-001, FR-007 · SC-003 | `IssueAccessTokenHandlerTests` | Simular confirmação ausente, não autorizada, ambígua ou com GUID vazio. Resultado `Denied`, sem chamar o assinador, mesmo indisponível. |
| FR-001, FR-007 · SC-003 | `JwtIssuanceTests` | Resolver o handler no host com chave válida e a fonte padrão real, sem substituí-la. Confirmar `Denied` sem token. |
| FR-001, FR-002 · SC-001 | `IssueAccessTokenHandlerTests`, `JwtIssuanceTests` | Confirmação válida lida uma vez, uma assinatura e resultado Bearer com vencimento coincidente. A emissão funciona com conexão inerte e sem consulta ao cadastro. |
| FR-003, FR-006 · SC-001, SC-004 | `JwtIssuanceTests` | Pedidos simultâneos para duas contas e para a mesma conta no mesmo segundo. Um token e um `jti` distintos por emissão, `sub` correto, sete campos permitidos e nenhum dado privado. |
| FR-004, FR-005 · SC-002 | `IssueAccessTokenHandlerTests`, `JwtBearerCompatibilityTests` | Seis instantes da história 2, virada de dia, precisão fracionária, prazo fixo sem parâmetro de duração e segunda emissão independente às 10:12. Não esperar 30 minutos. |
| FR-003, FR-007 · SC-003 | `JwtBearerCompatibilityTests`, `IssueAccessTokenHandlerTests` | O original é aceito no intervalo válido. Rejeitar conteúdo alterado, assinatura de chave diferente, emissor ou destinatário divergente. Falha após sucesso não reaproveita o token anterior. |
| FR-007, FR-008 · SC-004, SC-005 | `JwtStartupTests`, `JwtAvailabilityTests` | Ausência e invalidade da chave em inicializações distintas, aviso antes da emissão e nenhuma exposição. Chave pública isolada, Base64 inválido, material incompleto, tamanho insuficiente, emissor ou destino ausente e falha de assinatura resultam em indisponibilidade para identidade confirmada. |
| FR-007, FR-008 · SC-005 e regressões | `JwtAvailabilityTests` e suítes existentes | Tentativas repetidas continuam sem token. Com SQL temporário, categorias retornam 200 e oito itens em ambos os casos de chave. Cadastro continua em 201 com ID e Location, sem token. Transações, erros e OpenAPI preservados. |

**Saída da fase 1** — O desenho cobre todas as regras e não exige exceções à constituição. A decomposição em `tasks.md` pertence ao próximo comando, `$speckit-tasks`.
