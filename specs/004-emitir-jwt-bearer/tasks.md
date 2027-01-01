---
description: "Tarefas de implementação para a emissão interna de token JWT Bearer no FinanceNow"
---

# Tasks: Emissão de token JWT Bearer

**Feature 004** · [Especificação](spec.md) · [Plano](plan.md) · [Pesquisa](research.md) · [Modelo de dados](data-model.md) · [Contrato](contracts/emissao-jwt.md) · [Guia de validação](quickstart.md) · [Constituição](../../.specify/memory/constitution.md)

O FinanceNow emite uma credencial de 30 minutos para um fluxo interno que já confirmou uma única conta. A fonte padrão recusa a emissão. Somente os testes simulam o fluxo autorizado. Ficam fora desta entrega login, novas rotas, proteção de rotas existentes, emissão no cadastro, renovação, revogação e persistência de tokens.

## Formato e caminhos

- Os caminhos partem da raiz do repositório. Os links de documentação são relativos a este arquivo.
- Cada tarefa tem um ID sequencial. `[P]` indica trabalho em arquivos distintos que pode ocorrer em paralelo dentro dos grupos indicados ao final. `[US1]`, `[US2]` e `[US3]` identificam as histórias da especificação.
- Seguir o [guia de validação](quickstart.md) em PowerShell. Em cada rodada, registrar comando, teste, resultado esperado e observado, sem tokens, chaves, senhas ou dados pessoais. Marcar uma tarefa somente após verificar o resultado.

## Fase 1 — Preparação compartilhada

**Objetivo** — Conhecer o estado dos testes antes de alterar o projeto.

- [ ] T001 Conferir o SDK 11.0.1xx de `global.json` e o uso de Microsoft.Testing.Platform. Preparar LocalDB ou `ConnectionStrings__FinanceNowTests` em instância de teste para os catálogos descartáveis de `Tests/FinanceNow.Api.IntegrationTests/SqlServerDatabaseFixture.cs`.
- [ ] T002 Restaurar e executar separadamente `Tests/FinanceNow.UnitTests/FinanceNow.UnitTests.csproj` e `Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj` conforme o passo 1 de `specs/004-emitir-jwt-bearer/quickstart.md`. Registrar totais e falhas preexistentes.

## Fase 2 — RED das três histórias antes da implementação

**Pré-requisito obrigatório** — Obter primeiro uma falha de asserção no host atual. Escrever todos os testes das três histórias antes de implementar regras em `Src/`.

### Primeira falha observável

- [ ] T003 Criar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtStartupTests.cs` usando `Tests/FinanceNow.Api.IntegrationTests/FinanceNowApiFactory.cs` com conexão inerte. Antes de `CreateClient()`, capturar logs e sobrescrever em memória emissor, destinatário e chave para dois hosts independentes, um com chave vazia e outro com valor sintético inválido. Exigir inicialização bem-sucedida e um aviso `JwtSigningUnavailable` com `MissingKey` ou `InvalidKey` antes de qualquer emissão.
- [ ] T004 Descobrir e executar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtStartupTests.cs` com o filtro `$startup` do passo 2 de `specs/004-emitir-jwt-bearer/quickstart.md`, sem alterar produção. Comprovar a falha pela ausência do aviso e investigar qualquer sucesso inesperado antes de avançar.

### Suíte completa

- [ ] T005 Adicionar `Microsoft.AspNetCore.Authentication.JwtBearer` 11.0.1 apenas a `Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj` e restaurar o projeto para executar o consumidor Bearer real.
- [ ] T006 [P] Escrever em `Tests/FinanceNow.UnitTests/Application/Tokens/IssueAccessTokenHandlerTests.cs` os testes de `Handle()` sem parâmetros com fonte e assinador observáveis e relógio controlado. Cobrir leitura única, assinatura única, resultado Bearer, os casos de tempo descritos em T027, recusa antes da assinatura para identidade ausente, não autorizada, com `Guid.Empty`, desconhecida, incoerente ou conflitante, e indisponibilidade para retorno nulo, vazio ou em branco, inclusive após sucesso, sem reutilizar credencial. Verificar estados exclusivos e representação textual segura.
- [ ] T007 [P] Criar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtIssuanceTests.cs` com chave RSA efêmera e conexão inerte. Exigir `Denied` com a fonte real e chave válida. Com confirmações simuladas por escopo, emitir simultaneamente para A e B e para a mesma conta no mesmo segundo. Conferir ausência de consulta ao cadastro, um token por pedido, `sub` correto e contagens de tokens e `jti` distintos iguais ao total de emissões. Testar também a falha após sucesso e a confidencialidade dos logs conforme o cenário abaixo.
- [ ] T008 [P] Criar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtBearerCompatibilityTests.cs` para autenticar o JWT emitido pelo host, conferir o JSON original autenticado e testar os seis instantes da US2, fração de segundo, meia-noite e reemissão. Exigir rejeição de conteúdo alterado, chave pública de outro par, origem ou destino divergente inclusive por barra final, e limites ausentes ou invertidos, seguindo o perfil de teste abaixo. Conferir o sigilo dos diagnósticos do consumidor nos casos aceitos e rejeitados.
- [ ] T009 [P] Ampliar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtStartupTests.cs` com chave pública isolada, RSA inferior a 2.048 bits, tipo incompatível, Base64 inválido, DER truncado ou com bytes extras, valores em branco e falta de emissor ou destinatário. Verificar prioridade do erro da chave, um aviso seguro por host indisponível, ausência de aviso com configuração válida e recuperação ao reiniciar com configuração corrigida. Exigir `Unavailable` com identidade confirmada e `Denied` sem confirmação em cada configuração inválida.
- [ ] T010 [P] Criar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtAvailabilityTests.cs` na coleção `SqlServer`. Para chave ausente e inválida, verificar aviso antes da emissão, `GET /api/categorias` com 200 e oito itens e várias tentativas confirmadas com `Unavailable`. Conferir ausência de credencial, dados pessoais, senhas, segredos e detalhes internos em falhas e logs.
- [ ] T011 Depois de escrever T006–T010, declarar somente os tipos e assinaturas indispensáveis à compilação em `Src/FinanceNow.Application/Abstractions/IConfirmedIdentitySource.cs`, `Src/FinanceNow.Application/Abstractions/IAccessTokenSigner.cs`, `Src/FinanceNow.Application/Tokens/IdentityConfirmation.cs`, `Src/FinanceNow.Application/Tokens/AccessTokenData.cs`, `Src/FinanceNow.Application/Tokens/IssueAccessTokenResult.cs` e `Src/FinanceNow.Application/Tokens/IssueAccessTokenHandler.cs`, se necessários. Adiar política, configuração e assinatura até concluir o RED.
- [ ] T012 Descobrir as cinco classes e executar os filtros `$u` e `$i` do passo 3 de `specs/004-emitir-jwt-bearer/quickstart.md` com `--minimum-expected-tests 1 --zero-tests-policy strict`. Registrar as falhas de comportamento de emissão, prazo, recusa e indisponibilidade e identificar as asserções ainda encobertas por dependências.

**Falha após sucesso em T007** — Com configuração válida, capturar os logs desde a inicialização e obter uma credencial válida. Na emissão seguinte, provocar uma falha controlada na operação RSA, mantendo o adaptador de assinatura real. Exigir `Unavailable` sem exceção exposta, token parcial ou credencial anterior. Procurar nos registros das duas tentativas a credencial anterior e os valores sensíveis sintéticos, sem imprimi-los. O resultado esperado é zero ocorrências.

**Perfil de teste de T007 e T008** — Usar configurações sintéticas independentes do token. Em T008, registrar JwtBearer em provedor isolado, sem descoberta remota. Para cada tentativa, criar escopo e `DefaultHttpContext` novos, atribuir `RequestServices`, enviar `Authorization: Bearer <token>` e chamar `AuthenticateAsync("Bearer")`. Exigir assinatura com a chave pública de teste, RS256, tipo JWT, emissor e destinatário exatos, `MapInboundClaims = false` e `IgnoreTrailingSlashWhenValidatingAudience = false`. Usar `ClockSkew = TimeSpan.Zero` e `LifetimeValidator` com relógio controlado, ambos os limites obrigatórios e ordenados e `nbf <= agora && agora < exp`. Inspecionar o payload somente após validar a assinatura. Enumerar nomes, contagem, tipos e valores sem duplicatas conforme o [contrato](contracts/emissao-jwt.md). Evitar que as asserções imprimam o conteúdo da credencial ou da chave.

**Condição para começar o GREEN** — A suíte inteira está escrita e as falhas observáveis foram registradas. Se uma falha impedir outra asserção, reexecutar o caso assim que a dependência mínima existir, antes de implementar a regra correspondente. Erros de compilação, restauração, resolução de serviços ou SQL, testes ignorados, filtros vazios e falhas artificiais não demonstram RED. Preservar as verificações já verdes.

## Fase 3 — US1 · Emitir uma credencial para a conta correta (P1, MVP interno)

**Objetivo** — Entregar ao fluxo autorizado um JWT assinado, o tipo Bearer e o vencimento para a única conta confirmada, sem consultar o cadastro.

**Teste independente** — Com confirmação simulada, relógio fixo, conexão inerte e chave efêmera, autenticar cada emissão com a chave pública. Em chamadas simultâneas, conferir a conta de cada escopo e a unicidade de todos os tokens e identificadores, inclusive para a mesma conta no mesmo instante.

### Testes de contrato antes do GREEN

- [ ] T013 [P] [US1] Executar os casos de sucesso de `Tests/FinanceNow.UnitTests/Application/Tokens/IssueAccessTokenHandlerTests.cs`. Identificar a falha de `Handle()` ao consumir uma confirmação e entregar ao assinador os dados da mesma conta uma única vez.
- [ ] T014 [P] [US1] Executar os casos de emissão concorrente de `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtIssuanceTests.cs`. Conferir que o teste distingue cada escopo, comprova a falta da credencial esperada ou registra a dependência que ainda encobre essa asserção.

### Modelos e portas da Application

- [ ] T015 [P] [US1] Definir os estados em `Src/FinanceNow.Application/Tokens/IdentityConfirmation.cs`. `Confirmed` — “Um `AccountId` do tipo `Guid`, diferente de `Guid.Empty`, fornecido pela origem autorizada.” `Unconfirmed` — “Sem confirmação, origem não autorizada, identidade ausente ou vazia.” `Conflict` — “O fluxo não conseguiu vincular a confirmação a uma única conta.” “O estado padrão deve ser não confirmado.”
- [ ] T016 [P] [US1] Definir os campos imutáveis em `Src/FinanceNow.Application/Tokens/AccessTokenData.cs`. `AccountId` (`Guid`) — “Identificador estável da única conta confirmada.” `TokenId` (`Guid`) — “Novo valor não vazio gerado por `Guid.NewGuid()` a cada emissão. Independente da conta e do relógio.” `IssuedAtUtc` (`DateTimeOffset`) — “Uma leitura UTC de `TimeProvider`, convertida para segundos Unix inteiros e de volta a UTC.” `ExpiresAtUtc` (`DateTimeOffset`) — “Exatamente `IssuedAtUtc + 1.800 segundos`. Mesmo valor no JWT e no resultado entregue.”
- [ ] T017 [P] [US1] Modelar resultados mutuamente exclusivos em `Src/FinanceNow.Application/Tokens/IssueAccessTokenResult.cs` e impedir que `ToString()` revele o token. `Issued` — “`AccessToken` não vazio, `TokenType` igual a `Bearer`, `ExpiresAtUtc` em UTC.” “Exatamente uma credencial assinada. O texto do token não inclui o prefixo Bearer.” `Denied` — “Apenas o estado.” “Não identifica conta, motivo da recusa ou disponibilidade da chave.” `Unavailable` — “Apenas o estado.” “A identidade foi confirmada, mas não foi possível emitir com segurança. Sem token parcial ou reutilizado.” “Nenhum resultado de falha carrega um objeto de exceção, dados de conta, segredo, tipo ou vencimento.”
- [ ] T018 [P] [US1] Definir `IConfirmedIdentitySource.GetCurrent()` em `Src/FinanceNow.Application/Abstractions/IConfirmedIdentitySource.cs` para obter uma `IdentityConfirmation` do escopo atual, sem aceitar dados declarados pelo solicitante.
- [ ] T019 [P] [US1] Definir `IAccessTokenSigner.TrySign(AccessTokenData)` em `Src/FinanceNow.Application/Abstractions/IAccessTokenSigner.cs` para devolver o JWT compacto assinado ou ausência de valor em falhas esperadas.

### Implementação e integração

- [ ] T020 [US1] Implementar `Handle()` síncrono e sem argumentos em `Src/FinanceNow.Application/Tokens/IssueAccessTokenHandler.cs`. Ler a fonte uma vez, recusar por padrão e preparar dados apenas para uma única conta confirmada válida. Aplicar T016, pedir uma assinatura e devolver `Issued` com o mesmo vencimento ou `Unavailable` sem credencial. Não carregar a conta nem acessar rede ou banco.
- [ ] T021 [US1] Adicionar `Microsoft.IdentityModel.JsonWebTokens` e `Microsoft.IdentityModel.Protocols.OpenIdConnect` 8.19.2 a `Src/FinanceNow.Infrastructure/FinanceNow.Infrastructure.csproj`. Restaurar `Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj` e conferir o alinhamento transitivo indicado em `specs/004-emitir-jwt-bearer/research.md` antes de prosseguir.
- [ ] T022 [P] [US1] Implementar `Src/FinanceNow.Infrastructure/Tokens/UnconfirmedIdentitySource.cs` para retornar sempre `Unconfirmed` no host real. Preservar a confirmação simulada exclusivamente nos testes.
- [ ] T023 [P] [US1] Implementar `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` como assinador descartável com configuração externa válida e chave privada RSA PKCS#8 DER em Base64 de pelo menos 2.048 bits. Usar `JsonWebTokenHandler.CreateToken(SecurityTokenDescriptor)` com descritor novo por pedido, `alg=RS256` e `typ=JWT`. Restringir a sincronização ao uso do recurso RSA e descartar a chave com o host.
- [ ] T024 [US1] Mapear em `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` somente `iss` e `aud` como textos exatos da configuração, `sub` e `jti` como GUIDs `D` minúsculos, e `iat`, `nbf` e `exp` como segundos Unix inteiros explícitos. Usar `iat = nbf` e o vencimento de T016. Manter conta, datas, identificador e token locais à emissão.
- [ ] T025 [US1] Registrar a fonte por escopo e o assinador singleton em `AddInfrastructure(IConfiguration)` em `Src/FinanceNow.Infrastructure/DependencyInjection.cs`, preservando `AddFinanceNowInfrastructure(string)` e os requisitos de SQL. Registrar o handler por escopo e `TimeProvider.System` como singleton em `Src/FinanceNow.Api/Program.cs`, sem ativar autenticação global.
- [ ] T026 [US1] Reexecutar T013–T014 e os casos de autenticação de `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtBearerCompatibilityTests.cs`. Conferir os cinco cenários da US1, os sete campos permitidos, ausência de dados privados, aceitação do original e rejeição por alteração, chave, emissor ou destinatário incorretos. Verificar o sigilo dos logs de sucesso e `Denied` com a fonte padrão real.

**Critério de conclusão** — Um pedido confirmado produz uma credencial verificável e exclusiva para a conta correta. O MVP é demonstrável no ambiente de teste. As demais histórias P1 continuam obrigatórias para concluir a 004.

## Fase 4 — US2 · Conhecer o limite de 30 minutos (P1)

**Objetivo** — Garantir que o vencimento comunicado e o assinado coincidam e que cada emissão mantenha seu prazo fixo de 1.800 segundos.

**Teste independente** — Usar relógio controlado, sem esperas reais. Para uma emissão às 10:00:00 UTC, rejeitar 09:59:59, aceitar 10:00:00, 10:00:01 e 10:29:59, rejeitar 10:30:00 e 10:30:01.

### Testes de contrato antes dos ajustes

- [ ] T027 [P] [US2] Executar em `Tests/FinanceNow.UnitTests/Application/Tokens/IssueAccessTokenHandlerTests.cs` os casos de leitura única às 10:00:00,750 UTC, início às 10:00:00, vencimento às 10:30:00, virada de 23:45 para 00:15 do dia seguinte e reemissão às 10:12 com vencimento às 10:42. Confirmar que uma sugestão de prazo pelo fluxo anterior não altera a validade nem se torna parâmetro do handler.
- [ ] T028 [P] [US2] Executar em `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtBearerCompatibilityTests.cs` a tabela de seis instantes, a igualdade de `exp` e `ExpiresAtUtc` e a reutilização das duas credenciais em contextos independentes. Registrar falhas de precisão ou limite antes dos ajustes.

### Implementação e integração

- [ ] T029 [P] [US2] Conferir em `Src/FinanceNow.Application/Tokens/IssueAccessTokenHandler.cs` a regra de T016 e corrigir eventuais desvios demonstrados por T027. Converter a leitura única com `ToUnixTimeSeconds()` e `DateTimeOffset.FromUnixTimeSeconds`, somar 1.800 segundos ao início normalizado e reutilizar esse vencimento no resultado.
- [ ] T030 [P] [US2] Conferir em `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` que o descritor usa `IssuedAtUtc` para emissão e início e `ExpiresAtUtc` para expiração. Eliminar eventual data automática ou segunda leitura de relógio identificada por T028. Manter o cálculo do prazo somente na Application.
- [ ] T031 [US2] Reexecutar T027–T028 conforme o passo 4 de `specs/004-emitir-jwt-bearer/quickstart.md`. Confirmar `exp - iat = 1800`, início inclusivo, fim exclusivo e vencimentos independentes às 10:30 e 10:42 após uso e reemissão.

**Critério de conclusão** — Os três cenários da US2 passam, inclusive a rejeição no segundo exato do vencimento. Uma regra já satisfeita pela US1 permanece coberta sem implementação duplicada.

## Fase 5 — US3 · Impedir emissão indevida (P1)

**Objetivo** — Distinguir recusa por identidade de indisponibilidade técnica. Proteger os dados da conta e a credencial e manter as operações independentes disponíveis.

**Teste independente** — Usar a fonte padrão ou uma confirmação conflitante e verificar `Denied` sem assinatura. Em hosts separados com chave ausente e inválida, exigir o aviso seguro antes do primeiro pedido, `Unavailable` a cada tentativa confirmada e consulta de categorias funcional.

### Testes de contrato antes do GREEN

- [ ] T032 [P] [US3] Executar os casos negativos de `Tests/FinanceNow.UnitTests/Application/Tokens/IssueAccessTokenHandlerTests.cs`. Conferir precedência de `Denied` mesmo com assinador indisponível, zero chamadas de assinatura na recusa, resposta a retorno nulo, vazio ou em branco e falha de assinatura após sucesso.
- [ ] T033 [P] [US3] Executar `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtStartupTests.cs`. Para cada configuração inválida de T009, confirmar também `Unavailable` com fonte confirmada e verificar que a recusa sem confirmação oculta o estado da chave. Executar também a falha de assinatura após sucesso de `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtIssuanceTests.cs` e registrar os resultados antes da correção.

### Implementação e integração

- [ ] T034 [P] [US3] Completar as guardas de `Src/FinanceNow.Application/Tokens/IssueAccessTokenHandler.cs` conforme T032. Recusar confirmação ausente, padrão, desconhecida, incoerente, conflitante ou com `Guid.Empty` sem revelar existência de conta, sem escolher um identificador e sem chamar o assinador. Para confirmação válida, rejeitar token nulo, vazio ou em branco como `Unavailable` sem reaproveitar resultado anterior.
- [ ] T035 [P] [US3] Tratar em `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` falhas esperadas de configuração, importação e assinatura. Validar `Jwt:SigningKeyBase64` com consumo integral do PKCS#8 e o mínimo de 2.048 bits de T023, `Jwt:Issuer` e `Jwt:Audience` não vazios nem só espaços. Limpar buffers temporários e descartar recursos em falhas. Não usar chave alternativa, vazar exceções ou devolver token parcial.
- [ ] T036 [US3] Registrar em `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` um único aviso `JwtSigningUnavailable` na inicialização indisponível. Priorizar `MissingKey` ou `InvalidKey` sobre `MissingIssuer` e `MissingAudience`. Omitir valores, opções, exceções brutas, dados da conta e credenciais. Manter a configuração fixa até o próximo início do host.
- [ ] T037 [US3] Inicializar explicitamente o assinador singleton em `Src/FinanceNow.Api/Program.cs` após `builder.Build()` e antes de `app.Run()` usando o provedor existente e a configuração final. Permitir que o host inicie com configuração JWT inválida, preservando a validação de SQL e o descarte pelo contêiner.
- [ ] T038 [US3] Reexecutar T032–T033, a recusa pela fonte real e a falha após sucesso em `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtIssuanceTests.cs` e os dois cenários SQL de `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtAvailabilityTests.cs`. Confirmar os quatro cenários da US3, oito categorias com HTTP 200, aviso único e zero tokens em todas as recusas e falhas.

**Critério de conclusão** — A identidade tem precedência sobre o estado da chave. A configuração incorreta afeta somente a emissão, e a correção passa a valer no próximo início da aplicação.

## Fase 6 — Refatoração e regressão

- [ ] T039 Remover duplicação de montagem dos testes em `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtIssuanceTests.cs` e `Tests/FinanceNow.Api.IntegrationTests/Tokens/JwtBearerCompatibilityTests.cs` sem compartilhar identidade, relógio mutável, chave privada ou contexto entre cenários independentes. Reexecutar os filtros da 004 após cada refatoração.
- [ ] T040 [P] Revisar o tratamento de credenciais em `Src/FinanceNow.Infrastructure/Tokens/JwtAccessTokenSigner.cs` e `Src/FinanceNow.Application/Tokens/IssueAccessTokenResult.cs`. Verificar descarte, concorrência e ausência de segredos nos logs, asserções, arquivos versionados, imagens e configuração de `docker-compose.yml`. Manter a chave externa fora de argumentos e caches de Compose.
- [ ] T041 [P] Conferir `Src/FinanceNow.Application/FinanceNow.Application.csproj` e as referências resolvidas de `Src/FinanceNow.Infrastructure/FinanceNow.Infrastructure.csproj`, `Src/FinanceNow.Api/FinanceNow.Api.csproj` e `Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj` com o laço `dotnet package list` do passo 4 de `specs/004-emitir-jwt-bearer/quickstart.md`. Preservar Application dependente apenas de Domain, JwtBearer somente no consumidor de teste e as versões de `Microsoft.IdentityModel.*` e `System.IdentityModel.Tokens.Jwt` alinhadas em 8.19.2, sem suprimir avisos.
- [ ] T042 Executar os dois projetos completos e `git diff --check` pelo passo 5 de `specs/004-emitir-jwt-bearer/quickstart.md`. Comparar com T002 e registrar totais e evidências de RED, GREEN e REFACTOR. Conferir em `Tests/FinanceNow.Api.IntegrationTests/Users/RegisterUserContractTests.cs` o cadastro 201 com Location e somente o ID. Verificar categorias, transações, erros 400 com ProblemDetails e OpenAPI, sem novas rotas, permissões ou migrações.

**Critério de conclusão** — As cinco classes da 004 e as duas suítes completas passam, sem omitir testes nem enfraquecer asserções. O contrato HTTP e o modelo persistido permanecem inalterados.

## Dependências e ordem de execução

```text
Preparação T001–T002
  → RED inicial T003–T004
  → Suíte completa T005–T012
  → US1 T013–T026
      ├─ US2 T027–T031
      └─ US3 T032–T038
  → Refatoração e regressão T039–T042 após US2 e US3
```

- Executar T003–T004 sem nenhuma modificação em `Src/`. T005 libera a escrita paralela de T006–T010. T011 aguarda as cinco classes e T012 bloqueia todo o GREEN.
- Na US1, concluir T013–T014 antes dos modelos T015–T017. Em seguida definir as portas T018–T019, implementar a política T020, restaurar T021 e executar T022–T023 antes de T024–T026.
- US2 e US3 usam o emissor da US1 e podem ser testadas separadamente. Seguir a ordem US2 → US3 para editar os arquivos compartilhados do handler e do assinador. A US3 não depende do teste de fronteira da US2.
- Em cada história, repetir os casos focados após cada mudança. Quando uma dependência liberar uma asserção antes encoberta, voltar ao RED correspondente antes de implementar a regra. A refatoração final depende das três histórias aprovadas.

### Exemplos de execução paralela

Usar uma compilação atualizada antes de rodar filtros em paralelo com `--no-build`. Sem essa condição, executar os comandos do guia em série. Evitar duas compilações simultâneas dos mesmos projetos.

| Momento | Trabalho em paralelo | Ponto de encontro |
| --- | --- | --- |
| RED compartilhado | T006–T010, uma classe de teste por pessoa após T005 | T011 |
| US1 | T013 e T014 nos dois projetos. Depois, T015–T017 nos três modelos, T018 e T019 nas portas e T022 e T023 nos dois adaptadores, cada grupo após seus pré-requisitos | T020 para a Application e T024 para a Infrastructure |
| US2 | T027 e T028 nos testes de tempo. Depois, T029 no cálculo e T030 no mapeamento | T031 |
| US3 | T032 e T033 nos testes de falhas. Depois, T034 nas recusas e T035 na assinatura | T036–T038 |
| Revisão final | T040 no sigilo e T041 nas referências, após T039 | T042 |

## Rastreabilidade

Os números após cada história correspondem aos cenários de aceitação da [especificação](spec.md). As tarefas de teste da fase 2 atendem a mais de uma história.

| Requisitos | Cenários | Testes escritos antes do GREEN | Verificação |
| --- | --- | --- | --- |
| FR-001, FR-002, SC-001 | US1.1, US1.4 | T006, T007 | T013, T014, T026 |
| FR-003, FR-006, SC-001, SC-004 | US1.2, US1.3, US1.5 | T007, T008 | T026, T040 |
| FR-004, FR-005, SC-002 | US2.1, US2.2, US2.3 | T006, T008 | T027, T028, T031 |
| FR-001, FR-007, SC-003 | US3.1, US3.2 | T006, T007 | T026, T032, T038 |
| FR-003, FR-007, FR-008, SC-003, SC-004 | US3.3 | T006, T007, T008, T009 | T026, T032, T033, T038, T040 |
| FR-007, FR-008, SC-004, SC-005 | US3.4 | T003, T009, T010 | T004, T033, T038, T042 |

## Estratégia de implementação

1. **MVP interno** — Concluir as fases 1 a 3. Demonstrar a US1 com o fluxo autorizado simulado e o consumidor Bearer real em memória.
2. **Entrega incremental** — Comprovar o prazo da US2 e a recusa e disponibilidade da US3. Todas têm prioridade P1. Concluir a 004 somente após a regressão da fase 6.
3. **Trabalho em equipe** — Dividir os testes por classe e os adaptadores por arquivo. Integrar cada grupo antes de iniciar as tarefas dependentes e manter a fonte real sem confirmação até existir um fluxo autorizado.
