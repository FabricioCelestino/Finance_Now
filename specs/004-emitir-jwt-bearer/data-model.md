# Modelo de dados da emissão

[Plano](plan.md) · [Contrato de emissão](contracts/emissao-jwt.md) · [Especificação](spec.md)

Todos os dados da emissão são transitórios. A única ligação com o cadastro é o identificador `Guid` da conta. A funcionalidade não cria entidade persistente, sessão, tabela, índice ou migração.

## Identidade confirmada

O fluxo interno é responsável por confirmar a identidade e a existência da conta. A fonte de identidade pertence ao escopo da operação e entrega um único resultado ao handler.

| Estado de `IdentityConfirmation` | Dados e regra | Consequência |
| --- | --- | --- |
| `Confirmed` | Um `AccountId` do tipo `Guid`, diferente de `Guid.Empty`, fornecido pela origem autorizada. | O handler pode preparar a emissão. |
| `Unconfirmed` | Sem confirmação, origem não autorizada, identidade ausente ou vazia. | `Denied`. |
| `Conflict` | O fluxo não conseguiu vincular a confirmação a uma única conta. | `Denied`, sem escolher um dos identificadores. |

Falhar de forma segura se a fonte produzir um resultado ausente, desconhecido ou incoerente. O estado padrão deve ser não confirmado. Um identificador recebido isoladamente, inclusive o que o cadastro retorna, nunca cria uma confirmação. Não consultar o cadastro para reconstruir ou conferir a decisão.

## Dados para assinatura

Uma conta confirmada pode originar várias emissões. Cada emissão bem-sucedida corresponde a uma única credencial. O modelo imutável `AccessTokenData` pertence à Application.

| Campo | Tipo lógico | Regra |
| --- | --- | --- |
| `AccountId` | `Guid` | Identificador estável da única conta confirmada. |
| `TokenId` | `Guid` | Novo valor não vazio gerado por `Guid.NewGuid()` a cada emissão. Independente da conta e do relógio. |
| `IssuedAtUtc` | `DateTimeOffset` | Uma leitura UTC de `TimeProvider`, convertida para segundos Unix inteiros e de volta a UTC. |
| `ExpiresAtUtc` | `DateTimeOffset` | Exatamente `IssuedAtUtc + 1.800 segundos`. Mesmo valor no JWT e no resultado entregue. |

O intervalo é **[início, vencimento)**. Uma leitura às 10:00:00,750 UTC gera início às 10:00:00 UTC e expiração às 10:30:00 UTC na precisão do JWT. Às 10:30:00 UTC ele já expirou. Uma credencial emitida às 23:45:00 UTC vence às 00:15:00 UTC do dia seguinte. Uma segunda emissão não altera a primeira.

## Resultado da operação

`IssueAccessTokenResult` possui três alternativas mutuamente exclusivas. Somente a de sucesso contém uma credencial.

| Resultado | Conteúdo entregue | Invariantes |
| --- | --- | --- |
| `Issued` | `AccessToken` não vazio, `TokenType` igual a `Bearer`, `ExpiresAtUtc` em UTC. | Exatamente uma credencial assinada. O texto do token não inclui o prefixo Bearer. |
| `Denied` | Apenas o estado. | Não identifica conta, motivo da recusa ou disponibilidade da chave. |
| `Unavailable` | Apenas o estado. | A identidade foi confirmada, mas não foi possível emitir com segurança. Sem token parcial ou reutilizado. |

Evitar representação textual automática que reproduza `AccessToken`. Nenhum resultado de falha carrega um objeto de exceção, dados de conta, segredo, tipo ou vencimento. O contrato não recebe prazo, dados de senha, destinatário ou conjunto arbitrário de atributos.

## Estado do assinador

| Configuração do host ou evento | Estado e transição |
| --- | --- |
| Emissor e destinatário válidos, chave privada válida | O assinador fica pronto para o host atual. Somente a chave privada pode assinar. |
| Chave ausente, inválida ou parâmetros de destino/origem ausentes | O assinador fica indisponível. A inicialização registra um aviso seguro. As operações independentes seguem disponíveis. |
| Falha durante uma assinatura | Essa emissão retorna `Unavailable`. Descartar o resultado incompleto. Uma tentativa posterior não pode reutilizar dados da anterior. |
| Configuração corrigida | O próximo início do host lê novamente a configuração. Não há recarga automática planejada. |
| Encerramento do host | Liberar os recursos da chave privada. Os tokens não são armazenados pelo emissor. |

O assinador compartilha apenas a configuração do host e o material necessário à assinatura. Identidade, horários, identificador de emissão e credencial nunca ficam em estado global. O [contrato](contracts/emissao-jwt.md) define a representação externa dos campos assinados.
