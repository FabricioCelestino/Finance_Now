# Feature Specification: Autenticação com JWT Bearer

**Feature Branch**: `main`

**Created**: 2026-12-22

**Status**: Draft

**Input**: “Implementar JWT Bearer”

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Entrar com uma conta do FinanceNow (Priority: P1)

Como pessoa cadastrada, quero entrar com meu e-mail e minha senha para usar o FinanceNow sem repetir a senha a cada operação.

**Why this priority** — A pessoa precisa conseguir usar a conta que já criou. O token de acesso é a credencial temporária que ela recebe ao entrar.

**Independent Test** — Criar uma conta, conferir o resultado do cadastro e tentar entrar com dados corretos, incorretos e incompletos. Repetir o login com uma conta anterior à mudança.

**Acceptance Scenarios**

1. **Dado** que ainda não tenho uma conta, **quando** concluo um cadastro válido sem estar autenticado, **então** recebo a confirmação com o identificador da conta e posso fazer login separadamente. O cadastro por si só não inicia uma sessão.
2. **Dada** uma conta nova ou já existente, **quando** informo seu e-mail e a senha original, **então** recebo um token de acesso do tipo Bearer e a indicação de quando ele expira.
3. **Dados** um e-mail bem formado e uma senha preenchida, **quando** tento entrar com um endereço desconhecido ou com a senha incorreta de uma conta existente, **então** recebo a mesma recusa nos dois casos, sem token e sem indicação de qual dado está errado.
4. **Dado** um campo obrigatório em branco ou um e-mail malformado, **quando** tento entrar, **então** recebo a indicação do campo a corrigir, sem repetição dos valores enviados. Posso corrigir os dados e tentar novamente.

---

### User Story 2 - Acessar somente meus lançamentos (Priority: P1)

Como titular de uma conta, quero registrar e consultar minhas receitas e despesas com a garantia de que outra pessoa não possa vê-las mesmo que conheça o número do lançamento.

**Why this priority** — O cadastro é público. Cada conta precisa de um histórico privado, embora todas usem as mesmas categorias.

**Independent Test** — Usar duas contas com acesso válido e um lançamento antigo sem titular. Criar uma receita e uma despesa em cada conta. Consultar os quatro lançamentos com cada conta e sem apresentar credencial.

**Acceptance Scenarios**

1. **Dado** que não apresento uma credencial válida, **quando** tento consultar as categorias, registrar uma transação ou consultá-la pelo identificador, **então** sou orientado a entrar. Nenhuma operação revela dados ou cria lançamentos.
2. **Dadas** duas contas autenticadas, **quando** cada uma consulta as categorias, **então** ambas recebem o mesmo catálogo com quatro categorias de receita e quatro de despesa.
3. **Dado** que entrei na conta A, **quando** registro uma transação válida e sigo a referência recebida, **então** encontro os dados que enviei. Consigo consultá-los novamente ao entrar pela mesma conta em outra ocasião.
4. **Dado** que conheço o identificador de uma transação da conta A, **quando** a consulto pela conta B, **então** recebo a mesma indicação de transação não encontrada que receberia para um identificador inexistente.
5. **Dado** um lançamento antigo sem titular, **quando** qualquer pessoa cria uma conta, entra ou tenta consultar esse lançamento, **então** o registro permanece preservado, sem atribuição automática e sem revelar sua existência na consulta.

---

### User Story 3 - Retomar o uso após o vencimento (Priority: P2)

Como pessoa que deixou o FinanceNow aberto, quero saber quando preciso entrar novamente e conseguir retomar o uso sem duplicar um lançamento.

**Why this priority** — Limitar o tempo de acesso reduz o período em que uma credencial perdida pode ser usada. Uma recusa clara permite repetir com segurança a operação interrompida.

**Independent Test** — Com uma conta e um token emitido em horário conhecido, consultar as categorias antes do vencimento e tentar registrar a mesma despesa no vencimento, depois dele e após novo login.

**Acceptance Scenarios**

1. **Dado** um token emitido às 10:00:00, **quando** consulto as categorias às 10:14:59, **então** a consulta funciona e o vencimento continua marcado para as 10:15:00.
2. **Dado** o mesmo token, **quando** tento registrar uma despesa às 10:15:00 ou depois, **então** recebo a orientação para entrar novamente e a despesa não é criada.
3. **Dado** que o acesso venceu, **quando** entro novamente e reenvio a despesa uma vez, **então** a operação resulta em um único lançamento. O token anterior continua vencido.
4. **Dado** que entrei às 10:00 e novamente às 10:05 na mesma conta, **quando** consulto as categorias às 10:15 com cada token separadamente, **então** somente o segundo permite o acesso. Até o vencimento do primeiro, ambos permitem a consulta.

### Edge Cases

| Situação | Resultado esperado |
| --- | --- |
| O e-mail muda só em maiúsculas e minúsculas ou na forma de representar a mesma letra acentuada. | O login reconhece a mesma conta. Remover o acento pode identificar outra conta e não dá acesso à original. |
| A senha enviada difere apenas no uso de maiúsculas e minúsculas, em um espaço acrescentado ou na composição de um caractere acentuado. | A tentativa recebe a recusa genérica de credenciais incorretas. |
| E-mail ou senha ausente, vazio ou composto apenas por espaços. | O sistema identifica o campo obrigatório sem revelar se existe conta para o endereço. |
| Token ausente, ilegível, adulterado, sem assinatura válida, de origem desconhecida, destinado a outro serviço, sem vencimento, já vencido ou apresentado antes do início da validade. | O sistema exige autenticação e não executa a operação, mesmo que os dados do lançamento também sejam inválidos. |
| Token sem uma conta identificável, referente a uma conta inexistente ou apresentado junto com um segundo token. | O sistema recusa a operação e pede uma credencial válida. |
| A pessoa informa um titular ao registrar uma despesa ou receita. | O sistema rejeita esse campo e não cria lançamento. |
| Há acesso válido, mas a categoria é incompatível com o tipo da transação. | A pessoa recebe o erro de validação já previsto para a transação, sem gravação parcial. |
| Ocorre uma falha ao conferir as credenciais, emitir um token ou validar o acesso. | O sistema informa uma indisponibilidade sem conceder acesso, revelar detalhes internos ou executar a operação protegida. |
| Alguém tenta entrar ou usar um token por uma conexão desprotegida, ou inclui o token no endereço da consulta. | O sistema recusa o acesso sem reproduzir nem registrar a credencial. |
| Uma pessoa examina o token recebido e os registros de diagnóstico de uma tentativa bem-sucedida e de outra recusada. | O token não contém dados pessoais de contato, nomes, segredos ou lançamentos. Os registros não exibem senhas ou tokens. |

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** — O cadastro e o login devem ser acessíveis sem token. O cadastro continua a confirmar a criação da conta com seu identificador, sem iniciar uma sessão.
- **FR-002** — O login deve exigir e-mail e senha preenchidos. Dados ausentes ou em branco e e-mail com formato inválido devem gerar uma falha de validação que indique o campo e a regra, sem emitir token.
- **FR-003** — O FinanceNow deve localizar a conta pelas mesmas regras de equivalência do e-mail usadas no cadastro. A senha deve corresponder exatamente à que foi cadastrada, sem alterar caracteres, espaços ou acentos.
- **FR-004** — No login com e-mail bem formado e senha preenchida, o sistema deve responder “E-mail ou senha inválidos.” tanto para endereço desconhecido quanto para senha incorreta. A recusa deve ser idêntica nos dois casos, sem emitir token nem identificar a conta.
- **FR-005** — Ao confirmar as credenciais, o FinanceNow deve emitir um token de acesso JWT Bearer para uma única conta e informar o tipo e o vencimento. Quem apresenta o token válido exerce os direitos dessa conta durante a validade.
- **FR-006** — O token deve valer por 15 minutos a partir da emissão. Seu uso não prorroga esse prazo. Cada login tem seu próprio prazo e mantém os demais acessos válidos até os respectivos vencimentos. A partir do vencimento, o sistema deve recusar aquele token e orientar a pessoa a entrar novamente.
- **FR-007** — Listar categorias, registrar receitas ou despesas e consultar uma transação pelo identificador devem exigir um único token de acesso válido em cada operação. Sem ele, o sistema deve solicitar autenticação antes de validar dados financeiros ou informar se um registro existe.
- **FR-008** — O FinanceNow deve aceitar somente tokens de acesso que ele próprio emitiu para uso no serviço, com assinatura válida, conteúdo íntegro, validade em curso, vencimento definido e uma única conta existente identificada. Se qualquer condição faltar, deve recusar o acesso sem revelar o motivo técnico.
- **FR-009** — As contas autenticadas devem usar o mesmo catálogo de oito categorias padrão. As regras de validação dos lançamentos, a confirmação da criação e a referência para consulta permanecem as da funcionalidade 001.
- **FR-010** — Cada nova transação deve pertencer exclusivamente à conta autenticada no momento da criação. O sistema deve rejeitar qualquer tentativa de informar o titular nos dados do lançamento, sem criar a transação.
- **FR-011** — Apenas a conta titular pode consultar uma transação. Consultas autenticadas a lançamentos alheios, sem titular ou inexistentes devem produzir a mesma resposta de transação não encontrada, sem identificação do titular ou dados do lançamento.
- **FR-012** — O sistema deve preservar o conteúdo e os identificadores dos lançamentos anteriores sem titular. Cadastro, login e ordem de acesso não podem atribuir esses registros a uma conta.
- **FR-013** — O FinanceNow deve aceitar credenciais e emitir tokens somente em conexões protegidas. Deve recusar tokens enviados no endereço da consulta. O token deve identificar a conta sem incluir nome, e-mail, celular, senha, dados de verificação da senha ou lançamentos. O sistema deve omitir senhas e tokens dos endereços que gera, das mensagens de erro e dos registros de diagnóstico.
- **FR-014** — Se uma falha interna impedir a autenticação ou a validação do acesso, o sistema deve informar a indisponibilidade de forma genérica. Não deve emitir uma credencial, liberar dados ou criar uma transação nessa tentativa.

### Key Entities

- **Conta** — Identifica a pessoa cadastrada ao longo de diferentes acessos. Seu e-mail permite entrar e seu identificador permanece o mesmo entre sessões.
- **Token de acesso** — Credencial temporária que representa uma única conta perante o FinanceNow. Tem origem, destino e prazo de validade definidos.
- **Transação financeira** — Receita ou despesa privada da conta que a registrou. Um lançamento antigo pode ainda não ter titular conhecido.
- **Categoria padrão** — Classificação compartilhada. Usar a mesma categoria não dá acesso às transações de outra conta.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** — Nos cenários com uma conta nova e uma preexistente, 100% dos logins com os dados corretos permitem consultar categorias, registrar uma transação e reencontrá-la sem repetir a senha durante o período de acesso.
- **SC-002** — Em todos os casos de dados incompletos, a pessoa identifica o campo a corrigir e consegue entrar na tentativa seguinte com dados válidos. Com e-mail bem formado e senha preenchida, as respostas de login por e-mail desconhecido e por senha incorreta são indistinguíveis.
- **SC-003** — Para cada uma das três operações protegidas, 100% das tentativas sem acesso válido terminam sem fornecer dados nem criar lançamentos. Em todos os testes de vencimento, o acesso funciona no segundo anterior ao limite e é recusado no limite e depois dele.
- **SC-004** — Com duas contas, uma receita e uma despesa por conta, cada titular consegue rever seus dois lançamentos. Nenhuma das quatro consultas cruzadas revela dados ou confirma a existência do registro. Ambas as contas encontram as mesmas oito categorias.
- **SC-005** — Em uma base com lançamentos antigos sem titular, 100% desses registros conservam os dados e os identificadores após a mudança. Nenhum deles fica disponível para as contas testadas.
- **SC-006** — Em todos os cenários de sucesso e falha, a inspeção das mensagens de erro, dos endereços gerados pelo FinanceNow e dos registros de diagnóstico encontra zero senhas e zero tokens de acesso. Nenhuma falha interna simulada concede acesso.

## Assumptions

- O [cadastro de usuário (002)](../002-cadastro-usuario/spec.md) fornece as contas e as credenciais. O login usa o e-mail e a senha já cadastrados e dispensa uma nova etapa de confirmação de e-mail.
- Este rascunho prevê emissão pelo próprio FinanceNow e acesso de 15 minutos, sem renovação automática ou revogação antecipada. Recuperação de senha, segundo fator e login por terceiros ficam fora do escopo.
- Este rascunho adota a privacidade por conta. Para os novos lançamentos, essa premissa substitui a regra de usuário único da [especificação 001, FR-012 e cenário 1.4](../001-cadastro-transacao-financeira/spec.md). O catálogo permanece compartilhado, com consulta restrita às pessoas autenticadas.
- O histórico sem titular fica preservado e indisponível. Definir a titularidade desses registros, compartilhar lançamentos entre contas e criar operações de edição ou exclusão estão fora desta entrega.
