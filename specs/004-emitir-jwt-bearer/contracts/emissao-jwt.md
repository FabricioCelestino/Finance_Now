# Contrato interno de emissão e perfil do JWT

[Modelo de dados](../data-model.md) · [Guia de validação](../quickstart.md) · [Decisões técnicas](../research.md)

Este contrato descreve uma operação interna e a credencial que um consumidor consegue verificar. A API mantém os contratos HTTP e o OpenAPI atuais. Não há rota para solicitar, renovar ou verificar tokens.

## Operação da Application

| Participante | Contrato proposto |
| --- | --- |
| `IssueAccessTokenHandler.Handle()` | Operação síncrona, sem parâmetros externos. Retorna `IssueAccessTokenResult`. |
| `IConfirmedIdentitySource.GetCurrent()` | Retorna `IdentityConfirmation` do escopo atual. A origem padrão responde `Unconfirmed`. Os testes substituem a origem por uma confirmação controlada. |
| `TimeProvider.GetUtcNow()` | Uma leitura por preparação de emissão. O relógio do host é o padrão. Os testes controlam o tempo sem esperas reais. |
| `IAccessTokenSigner.TrySign(AccessTokenData)` | Retorna o JWT compacto assinado ou ausência de valor quando indisponível. Trata internamente erros de configuração ou de assinatura esperados. Não retorna credenciais parciais nem expõe exceções ao chamador. |

**Ordem de decisão**

1. Resolver a confirmação uma única vez. Sem uma origem autorizada e uma única conta válida, retornar `Denied` sem chamar o assinador. A recusa tem precedência mesmo se a configuração também estiver inválida.
2. Com confirmação válida, criar os dados temporais e o identificador de emissão. Não consultar o banco nem carregar a conta. O prazo é fixo. Uma sugestão de duração recebida por um fluxo anterior não atravessa esta interface.
3. Solicitar uma assinatura. Resultado ausente, vazio ou falha de assinatura produz `Unavailable`. Em caso de sucesso, devolver `Issued` com `AccessToken`, `TokenType = Bearer` e `ExpiresAtUtc`, conforme o [modelo](../data-model.md).
4. O consumidor interno deve tratar o token como segredo. Não registrar, incluir em URLs ou devolver em mensagens de erro. Nenhum estado interno cria uma nova resposta HTTP nesta entrega.

## Credencial emitida

JWT assinado em serialização compacta JWS. Cabeçalho com `alg = RS256` e `typ = JWT`. O algoritmo é fixo. A carga útil contém exatamente os sete campos abaixo. Não incluir campos duplicados, papéis, dados de perfil, senha, valores financeiros ou material de assinatura.

| Campo | Representação e origem |
| --- | --- |
| `iss` | Texto do emissor configurado, preservado exatamente. |
| `aud` | Texto do único destinatário configurado. |
| `sub` | `AccountId` no formato canônico de GUID `D`, em minúsculas. |
| `jti` | `TokenId` em formato `D` minúsculo, novo para cada emissão. |
| `iat` | Segundo Unix inteiro de `IssuedAtUtc`. |
| `nbf` | Mesmo valor de `iat`. |
| `exp` | Segundo Unix inteiro de `ExpiresAtUtc`, igual a `iat + 1800`. |

Especificar os tempos explicitamente no descritor, sem datas geradas por outro relógio. Uma alteração na carga útil deve invalidar a assinatura. Após autenticar a credencial, inspecionar o JSON original do payload, enumerar os nomes e verificar a contagem, a ausência de duplicatas e os tipos. As claims do usuário autenticado, sozinhas, não preservam necessariamente a estrutura JSON. Confrontar os valores com dados esperados independentes do código emissor.

## Configuração para o host

| Nome lógico | Fonte e validação |
| --- | --- |
| `Jwt:Issuer` | Identificador estável e não vazio do emissor FinanceNow. Exemplo de teste `urn:financenow:test:issuer`. |
| `Jwt:Audience` | Identificador estável e não vazio da API destinatária. Exemplo de teste `urn:financenow:test:api`. |
| `Jwt:SigningKeyBase64` | Segredo externo. Chave privada RSA PKCS#8 em DER codificada em Base64, com pelo menos 2.048 bits. A importação deve consumir todos os bytes. Na configuração por ambiente, o nome é `Jwt__SigningKeyBase64`. |

Rejeitar valores textuais vazios ou formados apenas por espaços. Tratar Base64 malformado, chave apenas pública, tipo incompatível, material truncado, dados excedentes e chave menor que o mínimo como configuração inválida. Nunca usar uma chave de reserva, exemplo ou chave efêmera no host real. Reservar as chaves efêmeras para os testes. Manter o segredo fora de arquivos versionados, imagens, caches de Compose, relatórios, argumentos de linha de comando e logs.

Ler a configuração final na inicialização. Com chave ausente ou inválida, produzir um aviso antes da primeira tentativa, identificável pelo evento `JwtSigningUnavailable` e um motivo controlado, como `MissingKey` ou `InvalidKey`. Se faltarem vários parâmetros, priorizar a causa relativa à chave. Para emissor ou destinatário ausentes, usar respectivamente `MissingIssuer` ou `MissingAudience`. Não registrar valores recebidos, objetos de configuração, conteúdo do JWT, exceções brutas ou dados da conta. O aviso não depende de uma tentativa de emissão. A aplicação segue atendendo às operações independentes.

## Verificação com Microsoft.AspNetCore.Authentication.JwtBearer

No projeto de integração, construir um provedor de serviços isolado com o esquema Bearer e o handler real. Para **cada tentativa**, criar um novo escopo e um novo `DefaultHttpContext`, atribuir os serviços desse escopo e fornecer a credencial no cabeçalho `Authorization` com o prefixo `Bearer `. Usar `AuthenticateAsync` para o esquema explícito. Não compartilhar o resultado de autenticação de uma tentativa com outra nem criar uma rota no produto.

- Configurar chave **pública** do par de teste, assinatura obrigatória, algoritmo permitido RS256, tipo JWT, emissor e destinatário exatos e mapeamento automático de claims desligado. Definir `IgnoreTrailingSlashWhenValidatingAudience = false` para que uma barra final adicional invalide o destinatário. Exigir validação local, sem descoberta remota. O valor de `iss` ou `aud` esperado deve vir da configuração de teste, nunca da própria credencial recebida.
- Exigir expiração e início, tolerância zero e validador de tempo explícito com relógio controlado. Rejeitar limites ausentes ou invertidos. Aceitar somente se `nbf <= agora` e `agora < exp`. Preservar a validação normal de origem, destinatário e assinatura. A [pesquisa](../research.md) explica a igualdade no vencimento.
- Exercitar uma credencial válida, conteúdo alterado, chave pública de outro par, emissor e público divergentes (inclusive por uma barra final), instante anterior ao início, vencimento exato e posterior. Conferir a identidade aceita, a validade assinada e a falta de vazamento nos diagnósticos. Nunca imprimir tokens ou chaves em falhas de asserção.

A verificação comprova o formato e a validade para o consumidor de teste. O registro de um esquema de autenticação no host da API e a proteção de rotas estão fora da 004.
