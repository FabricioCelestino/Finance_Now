# Guia de validação em TDD

Este roteiro acompanha a **implementação futura** da [004](spec.md). Os nomes novos abaixo são os previstos no [plano](plan.md). Execute em PowerShell na raiz do repositório. A capacidade é interna. A validação completa começa no fluxo autorizado simulado e termina no handler Bearer real em memória. Não há login, servidor externo de identidade nem rota de emissão para chamar com curl.

## 1. Preparar o ambiente e obter uma linha de base

- SDK 11.0.1xx compatível com `global.json` e acesso às fontes de pacotes. A restauração do projeto de integração inclui a API e suas dependências.
- Para os testes com banco, use LocalDB no Windows com `ConnectionStrings__FinanceNowTests` ausente ou forneça essa variável por configuração segura apontando para uma instância de **teste**. Em outras plataformas, a variável é obrigatória. Não use credenciais ou instâncias de produção.
- A [fixture SQL Server](../../Tests/FinanceNow.Api.IntegrationTests/SqlServerDatabaseFixture.cs) escolhe um catálogo temporário `FinanceNowTests_<guid>`, aplica migrações e o remove ao final. A conta de testes deve poder criar e remover esses bancos. Os testes de inicialização sem SQL, emissão e compatibilidade usam uma conexão inerte e não compartilham essa coleção.

```powershell
$unit = 'Tests/FinanceNow.UnitTests/FinanceNow.UnitTests.csproj'
$integration = 'Tests/FinanceNow.Api.IntegrationTests/FinanceNow.Api.IntegrationTests.csproj'
$infra = 'Src/FinanceNow.Infrastructure/FinanceNow.Infrastructure.csproj'
$api = 'Src/FinanceNow.Api/FinanceNow.Api.csproj'
$u = '/*/FinanceNow.UnitTests.Application.Tokens/*/*'
$i = '/*/FinanceNow.Api.IntegrationTests.Tokens/*/*'
$startup = '/*/FinanceNow.Api.IntegrationTests.Tokens/JwtStartupTests/*'
dotnet --version
dotnet restore $unit
dotnet restore $integration
dotnet test --project $unit --no-restore --minimum-expected-tests 1
dotnet test --project $integration --no-restore --minimum-expected-tests 1
```

Registrar os totais e eventuais falhas anteriores. Distinguir falhas de ambiente das que a 004 deve introduzir. Trabalhar por projeto evita depender do projeto Docker Compose incluído em `FinanceNow.sln`.

## 2. RED — obter uma falha antes de alterar a produção

Criar primeiro `JwtStartupTests` no namespace `FinanceNow.Api.IntegrationTests.Tokens`, usando só a [fábrica existente](../../Tests/FinanceNow.Api.IntegrationTests/FinanceNowApiFactory.cs) e o padrão de conexão inerte de [RegisterUserOpenApiTests](../../Tests/FinanceNow.Api.IntegrationTests/Users/RegisterUserOpenApiTests.cs). Ainda não chamar nenhum tipo futuro da 004.

1. Antes de iniciar o host, adicionar captura de logs e fornecer uma configuração final em memória por cenário. Definir emissor e destinatário de teste. Substituir explicitamente a chave por valor ausente ou vazio em um caso e por um valor inválido sintético no outro, impedindo herança de segredos da máquina.
2. Inicializar a fábrica com `CreateClient()`. Verificar que a inicialização termina e exigir o aviso seguro de [configuração indisponível](contracts/emissao-jwt.md) **antes da primeira emissão**. Não depender de uma requisição ao banco.
3. Rodar a descoberta e depois executar os testes. A ausência do aviso esperado no host atual precisa causar falha de asserção.

```powershell
dotnet test --project $integration --no-restore --list-tests text --filter-query $startup
dotnet test --project $integration --no-restore --filter-query $startup --minimum-expected-tests 1 --zero-tests-policy strict
```

**Condição para seguir** — Registrar o teste, o comportamento esperado e o observado. Se o teste passar de início, confirmar se verificou o evento específico e se a funcionalidade já existe. Não enfraquecer o teste para obter o resultado desejado.

## 3. RED — escrever toda a suíte da funcionalidade

Escrever os demais testes da [matriz de cobertura](plan.md#matriz-de-cobertura) antes de implementar qualquer regra. Adicionar a referência de teste a JwtBearer prevista na [pesquisa](research.md) para exercitar o consumidor real. Restaurar novamente após mudanças de referências. Se faltarem tipos para compilar, introduzir somente as declarações mínimas do contrato, sem política, acesso à configuração, geração de token ou assinatura. Não implementar a funcionalidade durante essa preparação.

```powershell
dotnet restore $integration
dotnet test --project $unit --no-restore --list-tests text --filter-query $u
dotnet test --project $integration --no-restore --list-tests text --filter-query $i
dotnet test --project $unit --no-restore --filter-query $u --minimum-expected-tests 1 --zero-tests-policy strict
dotnet test --project $integration --no-restore --filter-query $i --minimum-expected-tests 1 --zero-tests-policy strict
```

Conferir a descoberta de todas as classes previstas. Guardar evidência da falha de cada comportamento novo antes de implementá-lo, inclusive a falta da credencial com identidade válida, o prazo, a recusa sem confirmação e a indisponibilidade com chave inválida. Se uma falha anterior impedir avaliar outro comportamento, manter o teste escrito e demonstrar a falha específica assim que a dependência mínima existir, antes da regra correspondente. Regressões já protegidas podem permanecer verdes.

**Não contam como RED** erros de compilação, pacotes ausentes, falha de conexão, teste ignorado, simulação programada para falhar ou filtro sem testes. A descoberta sozinha não executa as asserções.

## 4. GREEN — executar os mesmos testes sem mudar o esperado

Após o RED, implementar o mínimo para satisfazer cada grupo. Repetir as execuções filtradas a cada mudança. Depois de incluir as dependências de produção, verificar também as versões resolvidas.

```powershell
dotnet restore $integration
foreach ($project in @($infra, $api, $integration)) {
    dotnet package list --project $project --include-transitive --no-restore
}
dotnet test --project $unit --no-restore --filter-query $u --minimum-expected-tests 1 --zero-tests-policy strict
dotnet test --project $integration --no-restore --filter-query $i --minimum-expected-tests 1 --zero-tests-policy strict
```

Conferir o alinhamento de IdentityModel e a presença do JwtBearer no consumidor de integração. A execução filtrada deve passar sem testes ignorados. Verificar o cadastro e as demais regressões também na suíte completa do passo 5.

| Prova | Resultado esperado |
| --- | --- |
| Emissão com fonte confirmada e chave efêmera | Uma credencial por pedido. Tipo Bearer, conta correta, origem e destino esperados, vencimento coincidente e somente os campos do [contrato](contracts/emissao-jwt.md). |
| Dois pedidos simultâneos | Escopos diferentes não misturam contas. Mesma conta e mesmo segundo produzem dois tokens e dois `jti` distintos. Nenhuma leitura do cadastro. |
| Prazo controlado | Para emissão às 10:00:00 UTC, recusar 09:59:59, aceitar 10:00:00, 10:00:01 e 10:29:59, recusar 10:30:00 e 10:30:01. Repetir a mudança de dia, a segunda emissão e o instante fracionário do [modelo](data-model.md). |
| Verificação independente | O handler Bearer aceita o original no prazo e rejeita o conteúdo alterado, a chave pública errada, origem ou destinatário incorretos. Cada tentativa usa outro contexto e escopo. |
| Recusa e indisponibilidade | Em uma fábrica com chave válida e a fonte padrão do host, confirmar `Denied` sem substituir a fonte. Repetir com fontes simuladas ausentes ou conflitantes, sem chamar o assinador. Com confirmação válida e falha de configuração ou assinatura, `Unavailable`, sem token. |
| Inicialização e regressão com SQL | Com chave ausente e inválida, verificar o aviso na inicialização, `GET /api/categorias` com 200 e oito categorias e tentativas repetidas de emissão sem token. O cadastro válido mantém 201, Location e somente o ID no corpo. |
| Confidencialidade | O token nunca aparece nos logs. Chave, senha e dados pessoais não aparecem em erros, diagnósticos ou saídas de teste. Nenhuma impressão do token ou dos segredos nas asserções. |

## 5. REFACTOR — comprovar a regressão completa

```powershell
dotnet test --project $unit --no-restore --minimum-expected-tests 1 --zero-tests-policy strict
dotnet test --project $integration --no-restore --minimum-expected-tests 1 --zero-tests-policy strict
git diff --check
```

Comparar os totais com a linha de base. Registrar os comandos, as falhas esperadas em RED e os resultados após GREEN e REFACTOR sem anexar credenciais. O conjunto completo deve passar com os testes antigos preservados. Conferir que não surgiram endpoints, requisitos de autenticação, alterações de OpenAPI ou migrações. Nenhum banco de aplicação precisa ser atualizado para esta funcionalidade.
