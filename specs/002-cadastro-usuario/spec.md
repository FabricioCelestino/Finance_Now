# Feature Specification: Cadastro de usuário

**Feature Branch**: `main`

**Created**: 2026-11-23

**Status**: Draft

**Input**: Cadastro de conta com primeiro nome, sobrenome, telefone celular com DDI e DDD, e-mail exclusivo e senha conforme as regras de validação.

## Clarifications

### Session 2026-11-23

- Q: De quais países o FinanceNow deve aceitar números de celular no cadastro? → A: Somente do Brasil, com DDI `+55`, DDD válido e nove dígitos locais.
- Q: Se o primeiro nome for `João`, uma senha que contenha `Joao` também deve ser rejeitada? → A: Sim. Ignorar acentos e diferenças entre maiúsculas e minúsculas ao procurar o primeiro nome ou o sobrenome na senha.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Criar uma conta (Priority: P1)

Como pessoa que deseja usar o FinanceNow, quero cadastrar meus dados e escolher uma senha para criar minha conta.

**Why this priority**: A criação da conta é o objetivo do cadastro.

**Independent Test**: Enviar os cinco dados válidos com um e-mail inédito, verificar a confirmação e tentar cadastrar novamente o mesmo e-mail.

**Acceptance Scenarios**

1. **Dado** um e-mail ainda disponível e os demais dados válidos, **quando** a pessoa enviar o cadastro, **então** o sistema deve criar uma conta e confirmar o sucesso.
2. **Dado** que já existe uma conta para o e-mail informado, **quando** alguém tentar se cadastrar com o mesmo endereço, inclusive com variação de maiúsculas e minúsculas, **então** o sistema deve rejeitar o cadastro e conservar a conta existente.
3. **Dado** um e-mail disponível, **quando** duas tentativas válidas de cadastro forem feitas simultaneamente com esse endereço, **então** apenas uma deve criar uma conta.

### User Story 2 - Corrigir os dados do cadastro (Priority: P2)

Como pessoa que encontrou um erro ao se cadastrar, quero identificar o campo e a regra que preciso corrigir para concluir o cadastro.

**Why this priority**: A indicação do erro permite corrigir os dados na tentativa seguinte.

**Independent Test**: Enviar um cadastro com apenas um campo inválido, verificar a indicação do campo e da regra, corrigir o valor e reenviar os dados.

**Acceptance Scenarios**

1. **Dado** um cadastro com um campo ausente, vazio ou inválido, **quando** a pessoa enviar os dados, **então** o sistema deve apontar o campo e a regra violada e nenhuma conta deve ser criada.
2. **Dado** que a pessoa corrigiu o campo após uma rejeição e que o e-mail informado está disponível, **quando** reenviar os dados válidos, **então** o sistema deve criar a conta e confirmar o sucesso.

### Edge Cases

Em cada caso, os campos que não estão sendo avaliados contêm valores válidos e o e-mail está disponível, salvo quando o próprio caso envolve duplicidade.

| Campo | Casos aceitos | Casos rejeitados |
| --- | --- | --- |
| Campos obrigatórios | Os cinco campos preenchidos com valores válidos. | Cada campo ausente, vazio ou composto somente por espaços em branco, testado individualmente. |
| Primeiro nome e sobrenome, cada um testado individualmente | 1 ou 30 letras, inclusive com acento. | 31 letras, dígito, hífen, apóstrofo ou espaço em branco em qualquer posição. |
| Celular | DDI `+55`, DDD brasileiro válido e número local de 9 dígitos compatível com a numeração móvel brasileira. | DDI estrangeiro ou ausente, DDD ausente ou inválido, número local vazio, com 8 ou 10 dígitos, com letras ou incompatível com a numeração móvel brasileira. |
| E-mail | Endereço inédito válido de exatamente 50 caracteres. | 51 caracteres, espaço em branco em qualquer posição, parte local ausente, domínio ausente, pontos consecutivos na parte local, domínio com rótulo vazio ou rótulo que começa ou termina com hífen. |
| Exclusividade do e-mail | Endereço válido ainda disponível. | Endereço já cadastrado, tanto com a grafia original quanto com mudança apenas de maiúsculas e minúsculas. |
| Comprimento da senha | 15 ou 25 caracteres, atendendo às demais regras. | 14 ou 26 caracteres, mesmo atendendo às demais regras. |
| Composição da senha | Pelo menos uma letra maiúscula, uma minúscula, um algarismo e um caractere especial, sem espaços em branco. | Senhas sem cada uma das quatro classes, testadas separadamente. Senha sem letras ou com espaço em branco em qualquer posição. |
| Dados pessoais na senha | Senha que atende às demais regras e não contém o primeiro nome nem o sobrenome. | Para João Ávila, rejeitar separadamente `Brisa!2026JOAOx` pelo primeiro nome e `Brisa!2026AVILAx` pelo sobrenome. Ambas atendem às demais regras de senha. |

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001** — O sistema deve exigir primeiro nome, sobrenome, telefone celular, e-mail e senha. Cada campo deve ter um valor preenchido.
- **FR-002** — O primeiro nome deve conter de 1 a 30 letras, inclusive acentuadas. Dígitos, caracteres especiais e espaços em branco são proibidos.
- **FR-003** — O sobrenome deve conter de 1 a 30 letras, inclusive acentuadas. Dígitos, caracteres especiais e espaços em branco são proibidos.
- **FR-004** — O cadastro deve aceitar somente celulares brasileiros com DDI `+55` e DDD brasileiro válido. O número local deve ter exatamente 9 dígitos e ser compatível com a numeração móvel brasileira. A contagem exclui o DDI e o DDD.
- **FR-005** — O e-mail deve ter até 50 caracteres no total, incluindo o `@` e o domínio, e não pode conter espaços em branco. Deve ter o formato válido de um endereço de e-mail, com parte local e domínio separados por um único `@`. Na parte local, pontos não podem aparecer no início, no fim ou em sequência. O domínio deve conter pelo menos dois rótulos separados por ponto, cada um com letras, algarismos ou hífens internos e pelo menos um caractere alfanumérico. `gmail.com` é um exemplo de domínio aceito.
- **FR-006** — O sistema deve rejeitar e-mails já cadastrados, comparando o endereço completo sem distinção entre maiúsculas e minúsculas. Tentativas simultâneas com o mesmo endereço podem criar no máximo uma conta.
- **FR-007** — A senha deve ter de 15 a 25 caracteres, inclusive, sem espaços em branco. Deve conter pelo menos uma letra maiúscula, uma letra minúscula, um algarismo e um caractere especial. Para esta regra, um caractere especial é um símbolo ou sinal de pontuação.
- **FR-008** — O sistema deve rejeitar a senha que contenha o primeiro nome ou o sobrenome completo como trecho contíguo em qualquer posição. Ao procurar cada nome na senha, a comparação deve ignorar acentos e diferenças entre maiúsculas e minúsculas.
- **FR-009** — O sistema deve criar a conta e confirmar o cadastro quando todos os dados forem válidos e o e-mail estiver disponível.
- **FR-010** — Quando um cadastro for rejeitado por uma regra de validação, o sistema deve indicar pelo menos um campo que causou a rejeição e a regra violada. A tentativa deve terminar sem criar uma conta.

### Key Entities *(include if feature involves data)*

- **Conta de usuário** — Representa a pessoa cadastrada. Reúne primeiro nome, sobrenome, telefone celular com DDI e DDD, e-mail exclusivo e a credencial de acesso definida no cadastro.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** — Em 100% dos casos de aceitação com os cinco dados válidos e e-mail disponível, a pessoa recebe confirmação e exatamente uma conta é criada por cadastro.
- **SC-002** — Em 100% dos casos da coluna *Casos rejeitados* da tabela de casos de fronteira, a pessoa recebe a indicação do campo e da regra violada, e a tentativa termina sem criar uma conta.
- **SC-003** — Em cada teste de tentativas simultâneas com o mesmo e-mail e com os demais dados válidos, exatamente uma conta fica cadastrada para o endereço.
- **SC-004** — Em 100% dos cenários de correção, a pessoa consegue concluir o cadastro na tentativa seguinte ao corrigir o único campo inválido e usar um e-mail disponível.

## Assumptions

- A validação do domínio de e-mail termina na análise de sua estrutura.
- O fluxo de cadastro termina com a confirmação de criação da conta.
