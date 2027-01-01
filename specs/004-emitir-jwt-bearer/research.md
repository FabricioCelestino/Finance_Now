# Pesquisa e decisões para emissão de JWT Bearer

**Fase 0 · 23/12/2026** · [Especificação 004](spec.md) · [Plano](plan.md)

A pesquisa cobre a emissão interna. A integração com um usuário real continua reservada para uma funcionalidade futura.

## 1. Emissor e consumidor do token

**Decisão** — Emitir um JWT assinado com `JsonWebTokenHandler.CreateToken(SecurityTokenDescriptor)` na Infrastructure. Exercitar o pacote solicitado, `Microsoft.AspNetCore.Authentication.JwtBearer`, com seu handler real dentro do projeto de integração. A verificação de interoperabilidade usará a chave pública e os valores esperados de emissor, destinatário e algoritmo.

**Motivo** — O [handler Bearer do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-11.0) autentica uma credencial recebida. A [API de criação do IdentityModel](https://learn.microsoft.com/en-us/dotnet/api/microsoft.identitymodel.jsonwebtokens.jsonwebtokenhandler.createtoken) permite produzir a credencial assinada. Manter o consumidor nos testes evita introduzir um esquema padrão de autenticação no host da API ou alterar operações públicas. Uma futura integração de login terá de definir o fluxo de autenticação apropriado antes de expor tokens a clientes.

**Alternativas consideradas** — Registrar autenticação global, criar um endpoint temporário ou emitir após o cadastro ampliaria a entrega. Ler o conteúdo do JWT sem verificar a assinatura não demonstra interoperabilidade.

## 2. Versões e dependências

**Decisão** — Adotar as referências abaixo na implementação. Conferir o grafo depois de restaurar. O plano não instala pacotes.

| Projeto | Referência direta proposta | Finalidade |
| --- | --- | --- |
| `FinanceNow.Api.IntegrationTests` | [Microsoft.AspNetCore.Authentication.JwtBearer 11.0.1](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer/11.0.1#dependencies-body-tab) | Validar com a versão de ASP.NET Core usada pelo projeto. Requer OpenIdConnect a partir de 8.19.2. |
| `FinanceNow.Infrastructure` | [Microsoft.IdentityModel.JsonWebTokens 8.19.2](https://www.nuget.org/packages/Microsoft.IdentityModel.JsonWebTokens/8.19.2) | Criar o JWT e usar os tipos de assinatura de `Microsoft.IdentityModel.Tokens` resolvidos pela dependência. |
| `FinanceNow.Infrastructure` | [Microsoft.IdentityModel.Protocols.OpenIdConnect 8.19.2](https://www.nuget.org/packages/Microsoft.IdentityModel.Protocols.OpenIdConnect/8.19.2) | Elevar a segunda cadeia já trazida pelo SQL Client e alinhar Protocols e System.IdentityModel.Tokens.Jwt. A referência serve ao alinhamento de versões e não ativa nenhum fluxo OIDC. |

**Motivo** — Os arquivos `project.assets.json` presentes na inspeção mostram `Microsoft.Data.SqlClient` 7.1.2 trazendo JsonWebTokens e OpenIdConnect na linha 8.16.0. Atualizar apenas o emissor pode deixar versões diferentes na aplicação publicada. Seguir a [orientação da equipe IdentityModel sobre versões transitivas](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/wiki/IdentityModel-8x#reminder). Conferir Infrastructure, API e testes, incluindo `Microsoft.IdentityModel.*` e `System.IdentityModel.Tokens.Jwt`. Se a restauração exigir outra versão compatível ou a auditoria indicar vulnerabilidade, realinhar a família antes de prosseguir, sem suprimir avisos.

**Alternativas consideradas** — Depender indiretamente do SqlClient para obter o emissor tornaria a capacidade de assinar dependente do provedor de banco. Referenciar JwtBearer na Application introduziria uma dependência da camada HTTP. A versão 11.0.1 do JwtBearer não estava no cache local consultado, portanto a restauração ainda precisa ser comprovada na implementação.

## 3. Identidade e dependências entre camadas

**Decisão** — Um handler de Application consulta uma fonte de identidade do escopo da solicitação. Essa fonte comunica se há uma única conta autorizada e confirmada. A implementação padrão informa ausência de confirmação. Uma fonte de teste representa o fluxo futuro, inclusive nos casos de conflito. A assinatura é acessada por outra abstração, implementada na Infrastructure.

**Motivo** — A [decisão da sessão de esclarecimentos](spec.md#clarifications) atribui a confirmação da identidade e da existência da conta ao fluxo anterior. `FinanceNowIdentityUser` já utiliza `Guid`. O cadastro responde com o identificador da conta, que isoladamente não comprova identidade. A emissão pode ser comprovada nos testes sem acesso ao banco e sem transformar um ID fornecido externamente em autorização.

**Alternativas consideradas** — Consultar de novo o Identity contrariaria a decisão. Aceitar um par de parâmetros como ID e indicação de autorização permitiria ao chamador declarar a própria confiança. Um usuário fixo em desenvolvimento abriria uma via indevida de emissão.

## 4. Assinatura, configuração e isolamento de falhas

**Decisão** — Usar RS256 com uma chave privada RSA de pelo menos 2.048 bits, fornecida externamente como PKCS#8 em Base64. A chave pública correspondente basta para a verificação. Identificar emissor e público por configuração. Inicializar o assinador uma vez por host, após a configuração final e antes de aceitar solicitações. Registrar aviso categórico e manter a emissão indisponível quando faltar configuração válida. Corrigir a configuração e reiniciar o host para recarregá-la.

**Motivo** — A [orientação do ASP.NET Core sobre chaves assimétricas](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-11.0#use-asymmetric-keys) permite separar emissor e verificador. A [RFC 7518, seção 3.3](https://www.rfc-editor.org/rfc/rfc7518.html#section-3.3) estabelece o tamanho mínimo. [Importar PKCS#8](https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.rsa.importpkcs8privatekey?view=net-11.0) permite rejeitar uma chave apenas pública e conferir quantos bytes foram consumidos. Base64 é uma codificação. Tratar o valor inteiro como segredo, seguindo as [orientações de configuração segura](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-11.0).

**Alternativas consideradas** — Com segredo simétrico, quem verifica também pode assinar. Uma chave gerada automaticamente no host esconderia uma configuração inválida. Interromper a inicialização por erro de chave contraria o SC-005. Recarga dinâmica e rotação ficam fora deste desenho.

## 5. Prazo, unicidade e validação de fronteira

**Decisão** — Consultar `TimeProvider` uma vez por emissão autorizada, em UTC. Usar o mesmo segundo Unix inteiro em `iat` e `nbf`, somar 1.800 para `exp` e derivar o vencimento exibido desse valor. Gerar um novo `Guid` para `jti` em cada emissão. No verificador isolado de testes, usar um relógio controlado, `ClockSkew = TimeSpan.Zero` e um `LifetimeValidator` que requer os dois limites e aplica `nbf <= agora < exp`.

**Motivo** — A [RFC 7519, seções 4.1.4 a 4.1.7](https://www.rfc-editor.org/rfc/rfc7519.html#section-4.1.4) exclui o vencimento e permite distinguir emissões pelo identificador. O [escritor do IdentityModel](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/8.19.2/src/Microsoft.IdentityModel.JsonWebTokens/JsonWebTokenHandler.CreateToken.cs) grava segundos inteiros. Na versão 8.19.2, a [tolerância padrão](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/8.19.2/src/Microsoft.IdentityModel.Tokens/TokenValidationParameters.cs) é de cinco minutos e a [comparação de expiração](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/8.19.2/src/Microsoft.IdentityModel.Tokens/ValidatorUtilities.cs) admite igualdade mesmo com tolerância zero. O [delegado de tempo](https://github.com/AzureAD/azure-activedirectory-identitymodel-extensions-for-dotnet/blob/8.19.2/src/Microsoft.IdentityModel.Tokens/Validators.cs) substitui essa validação. Exigir limites presentes e ordenados, sem substituir as verificações de assinatura, origem e destino.

**Alternativas consideradas** — Esperar 30 minutos introduziria lentidão e instabilidade. Para evitar que o teste apenas confirme a própria regra do relógio, verificar separadamente os campos assinados contra instantes esperados fixos e exercitar o handler real. Um identificador derivado apenas da conta e da hora colidiria em emissões simultâneas.

## 6. TDD antes da funcionalidade

**Decisão** — Começar com um teste de inicialização que já compila contra o host atual. Capturar logs antes de iniciar a fábrica com chave ausente. A primeira falha esperada é a ausência do aviso seguro. Escrever a suíte completa da 004 e comprovar falhas relevantes antes de implementar regras de produção. O [guia de validação](quickstart.md) separa descoberta, execução em vermelho e regressão.

**Motivo** — `FinanceNowApiFactory` permite substituir serviços em teste e `RegisterUserOpenApiTests` demonstra que a inicialização pode ser verificada sem conexão real ao banco. A [fábrica de integração do ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/test/integration-tests?view=aspnetcore-11.0#inject-mock-services) isola configuração e serviços. O projeto usa [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-test-mtp) com [filtros de consulta xUnit v3](https://xunit.net/docs/query-filter-language). A descoberta com `--list-tests text` foi conferida em binários existentes de ambos os projetos.

**Alternativas consideradas** — Falha de compilação isolada, ausência de testes, dependência indisponível e erro de SQL não demonstram falha de comportamento. Testes de regressão do cadastro podem passar desde o início. Registrar separadamente o que já estava protegido.
