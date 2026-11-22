# Especificação da funcionalidade: Cadastro de transações financeiras

**Feature Branch**: `001-cadastro-transacao-financeira`

**Created**: 2026-11-11

**Status**: Draft

**Input**: User description: Cadastrar receita ou despesa com descrição, valor, tipo, data de vencimento e categoria; validar dados; persistir o recurso e responder com HTTP 201 e Location. Disponibilizar categorias padrão e não revelar informações internas em falhas inesperadas.

## Clarifications

### Session 2026-11-11

- Q: As categorias padrão de receita e despesa devem ser compartilhadas por todos os usuários ou cada usuário deve ter sua própria cópia? → A: Catálogo padrão compartilhado por todos os usuários.
- Q: Cada transação deve ficar vinculada à conta de quem a cadastrou e ser acessível somente por essa conta? → A: Aplicação de usuário único, sem associação de transações a contas individuais.
- Q: Todas as transações devem usar exclusivamente o Real brasileiro (BRL)? → A: Somente BRL.
- Q: Como o sistema deve tratar valores informados com mais de duas casas decimais? → A: Rejeitar valores com mais de duas casas decimais.

## Cenários do usuário e testes

### História do usuário 1 - Registrar uma receita ou despesa (Prioridade: P1)

Como usuário, quero registrar uma receita ou despesa com uma categoria compatível para manter meu histórico financeiro organizado.

**Por que esta prioridade**: O registro de transações é o resultado principal desta funcionalidade.

**Teste independente**: Enviar um cadastro válido de cada tipo e confirmar que cada transação foi criada e pode ser identificada pela URL recebida na resposta.

**Cenários de aceitação**:

1. **Dado** que as categorias padrão estejam disponíveis, **quando** o usuário cadastrar uma receita com descrição preenchida, valor em BRL maior que zero, data válida, tipo receita e categoria de receita, **então** a transação será persistida e a resposta será HTTP 201 com o header Location apontando para o recurso criado.
2. **Dado** que as categorias padrão estejam disponíveis, **quando** o usuário cadastrar uma despesa com descrição preenchida, valor em BRL maior que zero, data válida, tipo despesa e categoria de despesa, **então** a transação será persistida e a resposta será HTTP 201 com o header Location apontando para o recurso criado.
3. **Dado** que a resposta de criação contenha um Location, **quando** o usuário acessar o recurso indicado por essa URL, **então** encontrará a transação recém-criada.
4. **Dado** que a aplicação opere em contexto de usuário único, **quando** uma transação for criada, **então** ela não será vinculada a uma conta individual.

### História do usuário 2 - Usar categorias padrão do sistema (Prioridade: P1)

Como usuário, quero encontrar categorias padrão de receita e despesa ao registrar minha primeira transação para classificá-la sem precisar criar categorias antes.

**Por que esta prioridade**: As categorias são obrigatórias para concluir um cadastro válido e precisam estar disponíveis no fluxo inicial.

**Teste independente**: Iniciar o cadastro sem categorias previamente provisionadas e confirmar que o conjunto padrão está disponível, com cada categoria vinculada ao tipo correto.

**Cenários de aceitação**:

1. **Dado** que ainda não existam categorias padrão, **quando** o sistema preparar o primeiro cadastro de transação, **então** disponibilizará Investimentos, Aluguel, Salário e Extras como categorias de receita, e Saúde, Transporte, Educação e Alimentação como categorias de despesa.
2. **Dado** que as categorias padrão já tenham sido disponibilizadas, **quando** um novo cadastro for iniciado, **então** o sistema manterá as mesmas categorias disponíveis sem criar duplicatas.

### História do usuário 3 - Receber retorno seguro em caso de falha (Prioridade: P2)

Como usuário, quero receber um erro compreensível quando o cadastro falhar inesperadamente, sem que detalhes internos ou dados sensíveis sejam expostos.

**Por que esta prioridade**: Uma resposta segura preserva a confidencialidade e evita revelar informações operacionais durante uma falha.

**Teste independente**: Simular uma falha inesperada durante o cadastro e inspecionar a resposta apresentada ao usuário.

**Cenários de aceitação**:

1. **Dado** que ocorra uma falha inesperada, **quando** o usuário tentar cadastrar uma transação, **então** receberá um status de erro apropriado e uma mensagem genérica, sem stack trace, consulta, credencial ou detalhe interno.

### Casos de borda

- Descrição ausente, vazia ou composta somente por espaços é inválida.
- Valor ausente, não numérico, negativo, igual a zero ou expresso com mais de duas casas decimais é inválido; somente valores monetários válidos maiores que zero e com precisão de até centavos podem ser cadastrados.
- Data ausente ou inexistente no calendário, incluindo dia, mês, ano ou combinação inválida (por exemplo, um dia que não existe naquele mês), é inválida.
- Categoria ausente, vazia, composta apenas por espaços, inexistente, com tipo diferente de receita ou despesa, ou incompatível com o tipo da transação é inválida.
- Tipo da transação ausente ou diferente de receita e despesa é inválido.
- Data de vencimento passada não é rejeitada por esta funcionalidade, pois não foi definida uma restrição de temporalidade.
- Uma tentativa inválida não deve criar a transação nem deixar dados parciais.

## Requisitos

### Requisitos funcionais

- **FR-001**: O sistema MUST permitir cadastrar uma transação financeira dos tipos receita ou despesa contendo descrição, valor expresso exclusivamente em Real brasileiro (BRL), tipo, data de vencimento e categoria.
- **FR-002**: O sistema MUST rejeitar descrição ausente, vazia ou composta apenas por espaços.
- **FR-003**: O campo `valor` MUST usar o tipo numérico `decimal(18,2)`. O sistema MUST rejeitar valores ausentes, inválidos, menores ou iguais a zero, acima do limite representável por `decimal(18,2)` ou expressos com mais de duas casas decimais; o sistema MUST NOT arredondar automaticamente valores com precisão excedente.
- **FR-004**: O sistema MUST rejeitar uma data de vencimento ausente ou que não corresponda a uma data real do calendário.
- **FR-005**: O sistema MUST rejeitar tipo da transação ausente ou diferente de receita e despesa.
- **FR-006**: O sistema MUST rejeitar categoria ausente, vazia ou composta apenas por espaços, inexistente, cujo tipo não seja receita ou despesa, ou cujo tipo não corresponda ao tipo da transação.
- **FR-007**: Antes de concluir o primeiro cadastro, o sistema MUST disponibilizar em um único catálogo compartilhado por todos os usuários as categorias padrão: Investimentos, Aluguel, Salário e Extras para receitas; Saúde, Transporte, Educação e Alimentação para despesas. A disponibilização repetida MUST NOT criar duplicatas.
- **FR-008**: Quando todos os dados forem válidos, o sistema MUST persistir a transação e responder HTTP 201 com o header Location apontando para o recurso criado.
- **FR-009**: Em falhas de validação, o sistema MUST responder HTTP 400 no formato ProblemDetails e não criar uma transação.
- **FR-010**: Em falhas inesperadas, o sistema MUST responder com status de erro apropriado e mensagem genérica, sem expor detalhes internos, stack traces ou informações sensíveis.
- **FR-011**: A representação pública da transação MUST conter somente os dados necessários ao uso do recurso e não expor informações internas de persistência.
- **FR-012**: O sistema MUST operar o cadastro em contexto de usuário único e não associar transações a contas individuais.

### Entidades principais

- **Transação financeira**: Registro de uma receita ou despesa com descrição, valor positivo expresso em BRL com até duas casas decimais, data de vencimento, tipo (receita ou despesa) e uma categoria compatível.
- **Categoria**: Classificação de transações com descrição e tipo (receita ou despesa). O conjunto padrão inclui quatro categorias de cada tipo, listadas em FR-007; cada transação cadastrada referencia uma categoria.

## Critérios de sucesso

### Resultados mensuráveis

- **SC-001**: Em 100% dos cadastros válidos de receita ou despesa, a transação fica persistida e a resposta contém HTTP 201 e Location para o recurso criado.
- **SC-002**: Em 100% dos casos de validação inválida descritos nesta especificação, a resposta é HTTP 400 e nenhuma transação é criada.
- **SC-003**: No fluxo inicial, todas as oito categorias padrão ficam disponíveis, quatro para cada tipo, e nenhum cadastro de categoria duplicada ocorre ao repetir a inicialização.
- **SC-004**: Em 100% das falhas inesperadas verificadas, a resposta não contém stack trace, credenciais, consultas ou outros detalhes internos e sensíveis.
- **SC-005**: Um usuário consegue identificar e acessar a transação criada seguindo o Location retornado, sem precisar informar um identificador adicional.

## Premissas

- As categorias padrão são fornecidas pelo sistema em um catálogo compartilhado por todos os usuários; categorias personalizadas não fazem parte do escopo descrito.
- O sistema garante que as categorias padrão estejam disponíveis antes de validar a categoria do primeiro cadastro de transação.
- Os valores de tipo aceitos são receita e despesa, e a categoria selecionada deve pertencer ao mesmo tipo.
- Todos os valores monetários são expressos em BRL; outras moedas e conversões cambiais não fazem parte do escopo descrito.
- Valores monetários aceitam no máximo duas casas decimais; valores mais precisos são rejeitados, sem arredondamento automático.
- A validação da data verifica sua existência no calendário; não há restrição para datas passadas ou futuras nesta funcionalidade.
- Esta aplicação opera em contexto de usuário único; transações não possuem associação por conta individual.
- O escopo funcional está restrito ao cadastro de transações; alteração e exclusão não fazem parte desta funcionalidade.
