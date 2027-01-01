# Feature Specification: Emissão de token JWT Bearer

**Feature Branch**: `main`

**Created**: 2026-12-23

**Status**: Draft

**Input**: Emitir token Bearer no formato JWT com validade de 30 minutos. Login fora do escopo. O pacote indicado para o planejamento é `Microsoft.AspNetCore.Authentication.JwtBearer`.

## Clarifications

### Session 2026-12-23

- Q: O emissor do JWT deve consultar o cadastro de usuários para confirmar que a conta existe antes de gerar o token? → A: Não. O fluxo interno autorizado confirma a identidade e a existência da conta antes de solicitar o token. O emissor usa essa confirmação sem consultar o cadastro novamente.
- Q: Se um mesmo usuário receber dois tokens no mesmo instante, eles devem ser diferentes entre si? → A: Sim. Cada emissão deve gerar um token distinto com identificador exclusivo (`jti`), mesmo para a mesma conta no mesmo instante.
- Q: Se a chave de assinatura do JWT estiver ausente ou inválida, o FinanceNow deve iniciar normalmente ou impedir a inicialização da aplicação? → A: O FinanceNow deve iniciar normalmente, registrar o problema sem expor a chave e manter apenas a emissão de tokens indisponível enquanto a chave estiver ausente ou inválida.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Emitir uma credencial para a conta correta (Priority: P1)

Como titular de uma conta, quero que a credencial emitida em meu nome represente somente a minha conta e informe até quando poderá ser usada.

**Why this priority** — Um token Bearer é uma credencial que pode ser usada por quem a possui. O FinanceNow precisa ter certeza de qual conta ele representa antes de entregá-lo.

**Independent Test** — Simular um fluxo interno autorizado que já confirmou a identidade de duas pessoas. Pedir uma emissão para cada uma, conferir a conta representada e verificar os dados entregues ao solicitante.

**Acceptance Scenarios**

1. **Dada** uma única conta confirmada por um fluxo autorizado e estando disponível o emissor, **quando** esse fluxo solicita a emissão, **então** recebe um token de acesso assinado no formato JWT, a indicação do tipo Bearer e o instante de vencimento.
2. **Dadas** solicitações simultâneas para as contas A e B, **quando** as emissões terminam, **então** cada solicitante recebe somente a credencial da conta que confirmou. A origem e o destino de ambas as credenciais são verificáveis.
3. **Dada** uma emissão concluída, **quando** se examina a credencial, **então** é possível identificar a conta pelo seu identificador estável, sem expor nome, e-mail, telefone, senha ou dados financeiros.
4. **Dado** que o fluxo autorizado já confirmou a identidade e a existência da conta, **quando** o cadastro fica indisponível depois dessa confirmação e o emissor continua disponível, **então** o emissor entrega o token para a conta confirmada sem fazer nova consulta ao cadastro.
5. **Dadas** duas solicitações válidas para a mesma conta, **quando** os tokens são emitidos no mesmo instante, **então** ambos identificam a mesma conta e vencem 30 minutos depois, mas têm valores e identificadores de emissão (`jti`) distintos.

---

### User Story 2 - Conhecer o limite de 30 minutos (Priority: P1)

Como titular, quero que o prazo da minha credencial seja previsível, mesmo que ela seja usada várias vezes ou que eu receba outra.

**Why this priority** — Um vencimento fixo limita o período de uso de uma credencial que tenha sido perdida ou compartilhada por engano.

**Independent Test** — Fixar a emissão às 10:00:00 e conferir a validade indicada na credencial e no resultado entregue ao solicitante. Conferir o início e o fim do período, inclusive o segundo anterior e o posterior a cada limite.

**Acceptance Scenarios**

1. **Dada** uma emissão às 10:00:00, **quando** o solicitante confere o prazo, **então** a validade começa às 10:00:00 e termina às 10:30:00, tanto no token quanto no resultado da emissão.
2. **Dada** essa credencial, **quando** seu prazo é verificado nos instantes abaixo, **então** o resultado deve seguir a tabela de validade.
3. **Dada** a primeira emissão às 10:00:00, **quando** a mesma conta recebe outra credencial às 10:12:00, **então** a primeira continua com vencimento às 10:30:00 e a segunda vence às 10:42:00. O uso de qualquer uma delas não estende esses prazos.

| Instante de verificação | Validade da credencial emitida às 10:00:00 |
| --- | --- |
| 09:59:59 | Ainda não começou. |
| 10:00:00, 10:00:01 e 10:29:59 | Dentro do prazo. |
| 10:30:00 e 10:30:01 | Expirada. |

---

### User Story 3 - Impedir emissão indevida (Priority: P1)

Como titular, quero que conhecer meu identificador ou meu e-mail seja insuficiente para obter uma credencial em meu nome.

**Why this priority** — A emissão indevida permitiria que outra pessoa se apresentasse como titular.

**Independent Test** — Tentar emitir sem confirmação de identidade, com identidades conflitantes e com a emissão indisponível. Conferir o resultado e os registros de diagnóstico de cada tentativa. Iniciar o FinanceNow uma vez sem chave de assinatura e outra com chave inválida. Em cada caso, consultar as categorias e solicitar um token para uma identidade confirmada.

**Acceptance Scenarios**

1. **Dado** somente um identificador ou e-mail informado por uma pessoa, **quando** ela tenta obter um token, **então** nenhuma credencial é emitida e a tentativa não confirma se a conta existe.
2. **Dada** uma solicitação interna, **quando** há informações conflitantes sobre qual conta foi confirmada, **então** o FinanceNow recusa a solicitação sem emitir token.
3. **Dada** uma falha que impede garantir a autenticidade do token, **quando** o fluxo autorizado pede a emissão, **então** recebe uma indicação de indisponibilidade, sem token parcial, dados da conta ou detalhes internos.
4. **Dado** que a chave de assinatura está ausente ou inválida e as demais configurações estão corretas, **quando** o FinanceNow inicia, **então** a aplicação registra o problema sem revelar a chave, a consulta de categorias permanece disponível e toda solicitação autorizada de emissão recebe uma indicação de indisponibilidade, sem token.

### Edge Cases

| Situação | Resultado esperado |
| --- | --- |
| A identidade está ausente, vazia, é ambígua ou vem de uma origem sem autorização. | A emissão é recusada sem fornecer uma credencial. |
| A emissão ocorre às 23:45:00. | O vencimento ocorre às 00:15:00 do dia seguinte, na mesma referência de tempo. |
| Uma solicitação válida contém uma sugestão de prazo diferente. | O FinanceNow ignora o prazo sugerido e emite o token com os 30 minutos previstos. |
| Falta a identificação do emissor ou do destinatário, ou não é possível assinar a credencial. | A emissão termina sem entregar token e indica indisponibilidade. |
| A chave de assinatura continua ausente ou inválida após a inicialização. | Mesmo após várias tentativas autorizadas, nenhuma credencial é emitida. As operações independentes da emissão continuam disponíveis. |
| O conteúdo de um token é alterado depois da emissão. | A verificação de autenticidade deixa de reconhecer o conteúdo como emitido pelo FinanceNow. |
| Uma emissão funciona e outra falha. | Nenhum dos registros de diagnóstico inclui o token, a senha ou segredos de assinatura. A falha não reproduz a credencial anterior. |
| Uma pessoa conclui o cadastro de uma nova conta. | O cadastro continua retornando apenas a confirmação com o identificador, sem emitir token automaticamente. |

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** — O fluxo interno autorizado deve confirmar a identidade e a existência de uma única conta antes de solicitar o token. O emissor deve usar essa confirmação sem consultar novamente o cadastro de usuários. Dados declarados diretamente por uma pessoa não bastam para autorizar a emissão.
- **FR-002** — Quando a condição do FR-001 for atendida e o emissor puder identificar a origem, definir o destino e assinar a credencial, o FinanceNow deve entregar ao fluxo solicitante exatamente um token de acesso no formato JWT, seu tipo Bearer e seu vencimento por solicitação.
- **FR-003** — O token deve ser assinado e permitir verificar a origem, o destinatário, a conta confirmada, o instante de emissão e o vencimento. Cada emissão deve gerar um token distinto com identificador exclusivo (`jti`), inclusive para a mesma conta no mesmo instante. Alterações no conteúdo devem ser detectáveis.
- **FR-004** — A validade deve começar no instante da emissão e terminar exatamente 30 minutos depois, equivalentes a 1.800 segundos. O instante de vencimento já está fora da validade. O prazo comunicado ao solicitante deve coincidir com o do token.
- **FR-005** — O prazo é fixo e independente para cada emissão. O solicitante não pode personalizá-lo. Usar o token ou emitir outro para a mesma conta não altera o vencimento original.
- **FR-006** — A credencial deve identificar o titular somente pelo identificador da conta. Deve excluir nomes, dados de contato, senhas, dados de verificação de senha, segredos de assinatura e informações financeiras.
- **FR-007** — Se faltar autorização ou houver dúvida sobre a identidade, o FinanceNow deve recusar a emissão sem confirmar a existência de uma conta. Se não puder garantir a origem, o destino ou a assinatura, deve indicar indisponibilidade. Nenhuma dessas falhas pode entregar uma credencial. A ausência ou invalidade da chave de assinatura não deve impedir a inicialização do FinanceNow nem afetar as demais operações. Enquanto essa condição persistir, a emissão deve permanecer indisponível.
- **FR-008** — Na inicialização, o FinanceNow deve registrar se a chave de assinatura está ausente ou inválida, sem revelar seu valor. Mensagens de erro e registros de diagnóstico devem omitir tokens, senhas e segredos de assinatura. Mensagens de erro também devem omitir dados da conta e detalhes internos.

### Key Entities

- **Identidade confirmada** — Identidade vinculada a uma única conta cuja existência o fluxo autorizado já verificou.
- **Token de acesso** — Credencial temporária de uma conta, emitida para o FinanceNow, com origem, destino e período de validade verificáveis. O identificador da conta indica o titular. O identificador de emissão (`jti`) distingue cada token.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** — Com o emissor disponível, 100% das solicitações válidas produzem uma credencial por solicitação para a conta correta, inclusive quando duas contas a solicitam simultaneamente. Em cada conjunto de emissões, o número de tokens distintos e o de identificadores de emissão (`jti`) distintos devem ser iguais ao número de emissões, mesmo para uma única conta no mesmo instante. O solicitante identifica o tipo e o vencimento sem interpretar o conteúdo da credencial.
- **SC-002** — Todas as verificações reproduzem a tabela de validade da história 2, inclusive quando o período atravessa a meia-noite. A diferença entre emissão e vencimento é sempre de 1.800 segundos.
- **SC-003** — Nenhuma tentativa sem autorização, com identidade ausente ou conflitante ou com falha de emissão entrega uma credencial. Todas as alterações de conteúdo simuladas são detectadas na verificação de autenticidade.
- **SC-004** — Em todos os casos de aceitação, há zero ocorrências dos dados proibidos na credencial e zero exposições de credenciais ou segredos em erros e registros de diagnóstico.
- **SC-005** — Nos dois cenários de inicialização com problema na chave de assinatura (ausente e inválida), o FinanceNow inicia, registra o problema sem expor a chave e permite consultar as categorias. Em 100% das tentativas autorizadas enquanto o problema persistir, o resultado indica indisponibilidade e nenhum token é entregue.

## Assumptions

- Esta especificação define o escopo atual da emissão e prevalece sobre o [rascunho 003](../003-autenticacao-jwt-bearer/spec.md) para essa finalidade. Não há dependência de implementar as histórias daquele rascunho.
- O FinanceNow é o emissor e o destinatário previsto. A identidade usa o identificador da conta criada pelo [cadastro 002](../002-cadastro-usuario/spec.md).
- A emissão é uma capacidade interna. Nos testes, um fluxo autorizado simulará a confirmação da identidade e da existência da conta. Sua integração com uma jornada real fica para outra entrega.
- Login, conferência de senha, emissão pública ou automática no cadastro, renovação, revogação e mudanças nas permissões de categorias e transações ficam fora do escopo. A verificação do token emitido serve para demonstrar sua validade e não exige proteger as operações existentes.
