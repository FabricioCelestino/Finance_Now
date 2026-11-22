# Data Model: Cadastro de transações financeiras

## Entidades

### Category

| Campo | Tipo lógico | Obrigatório | Regra |
|---|---|---:|---|
| `Id` | inteiro / SQL `int` | Sim | Chave primária. IDs estáveis para as oito categorias gerenciadas pela migration. |
| `Description` | texto / SQL `nvarchar(100)` | Sim | Nome da categoria; os valores padrão são os definidos abaixo. |
| `Type` | `TransactionType` / SQL `nvarchar(16)` | Sim | Somente `Receita` ou `Despesa`. |

Índice único recomendado: (`Type`, `Description`). Uma categoria pode ser referenciada por muitas transações. O catálogo é compartilhado; não há chave de usuário.

### FinancialTransaction

| Campo | Tipo lógico | Obrigatório | Regra |
|---|---|---:|---|
| `Id` | inteiro longo / SQL `bigint` | Sim | Chave primária gerada pela base; identifica o recurso REST. |
| `Description` | texto / SQL `nvarchar(max)` | Sim | Não pode ser nula, vazia ou composta somente por espaços. A especificação não define limite máximo de negócio. |
| `Amount` | `decimal` / SQL `decimal(18,2)` | Sim | BRL, maior que zero e no máximo `9999999999999999.99`; rejeitar mais de duas casas decimais e overflow, sem arredondamento. |
| `Type` | `TransactionType` / SQL `nvarchar(16)` | Sim | Somente `Receita` ou `Despesa`; deve ser igual ao tipo da categoria. |
| `DueDate` | `DateOnly` / SQL `date` | Sim | Data de calendário válida; datas passadas são aceitas. |
| `CategoryId` | inteiro / SQL `int` | Sim | Chave estrangeira para `Category.Id`; categoria deve existir e ter o mesmo tipo da transação. |

Uma transação referencia exatamente uma categoria. A categoria pode ser usada por zero ou mais transações. Transações não possuem estado adicional nem associação a proprietário, pois o sistema é de usuário único.

## Enumeração

`TransactionType` representa `Receita` ou `Despesa`. Na API os valores são as strings minúsculas `receita` e `despesa`. A persistência deve manter representação estável e restringir valores aos dois tipos permitidos.

## Catálogo inicial

| ID estável | Tipo | Descrição padrão |
|---:|---|---|
| 1 | Receita | Investimentos |
| 2 | Receita | Aluguel |
| 3 | Receita | Salário |
| 4 | Receita | Extras |
| 5 | Despesa | Saúde |
| 6 | Despesa | Transporte |
| 7 | Despesa | Educação |
| 8 | Despesa | Alimentação |

O catálogo será inserido por dados estáticos gerenciados por migration (`HasData`) com IDs fixos. A migration deve criar o catálogo antes de a API receber solicitações. O índice único por tipo e descrição protege contra duplicatas.

## Validação e persistência

- A camada Application valida descrição não branca, valor positivo dentro da faixa `decimal(18,2)` e escala até centavos, tipo permitido, existência da categoria e compatibilidade entre tipo da transação e categoria antes de salvar.
- A migration deve restringir os campos `Type` de categoria e transação aos dois valores válidos; a Application também verifica a compatibilidade entre os tipos relacionados.
- O parsing HTTP de `dataVencimento` aceita o formato de data ISO `YYYY-MM-DD`; datas inexistentes no calendário retornam validação HTTP 400.
- O valor é persistido com `decimal(18,2)`. Esse formato tem teto técnico de magnitude embora não haja teto de negócio especificado; rejeitar overflow com resposta de validação, sem arredondar ou persistir parcialmente.
- A chave estrangeira impede transações com categoria inexistente. O caso de tipo incompatível é rejeitado na Application; o teste de integração valida que nenhuma transação é criada.
- Falha de validação não persiste dados. A operação de inclusão deve usar uma única chamada de salvamento EF Core, que executa as alterações em transação quando o provider suporta transações.

## Migrations

Criar uma migration inicial com `Categories`, `FinancialTransactions`, chave estrangeira, restrições/índices e as oito categorias fixas. Não usar `EnsureCreated` junto com migrations. Aplicar a migration no ambiente antes de iniciar a API.
