# Modelo de dados do cadastro

## Cadastro recebido

| Campo | Tipo e regra |
| --- | --- |
| primeiroNome | Texto obrigatório. De 1 a 30 letras Unicode após normalização NFC, com acentos aceitos. |
| sobrenome | Mesmas regras do primeiro nome, verificadas separadamente. |
| telefoneCelular | Texto obrigatório no formato contínuo +55, DDD brasileiro de dois dígitos e nove dígitos locais. Validar o DDD e prefixo pelo [plano de numeração](research.md#numeração-brasileira). |
| email | Texto obrigatório, endereço sintaticamente válido, até 50 caracteres Unicode e sem espaços em branco. Comparação de unicidade pelo endereço completo normalizado. |
| senha | Texto obrigatório de 15 a 25 caracteres Unicode. Exige maiúscula, minúscula, algarismo e símbolo ou pontuação. Espaços em branco são inválidos. Rejeitar a ocorrência contígua do primeiro nome ou do sobrenome completos após ignorar caixa e acentos. |

## Conta persistida

O tipo de persistência deriva de IdentityUser com chave Guid. O mapeamento fica na Infrastructure e o contrato HTTP usa DTOs próprios.

| Dado | Mapeamento |
| --- | --- |
| Id | Guid gerado na criação. Único, imutável e devolvido no DTO de confirmação. |
| FirstName / LastName | Valores validados em NFC. Colunas Unicode obrigatórias com capacidade de 60 unidades UTF-16 cada para acomodar 30 letras Unicode. |
| PhoneNumber | Valor canônico aceito, armazenado como texto obrigatório de 14 caracteres. PhoneNumberConfirmed começa falso. |
| Email | Endereço aceito em sua grafia original. Coluna Unicode obrigatória com espaço para até 50 valores escalares, inclusive caracteres suplementares. EmailConfirmed começa falso. |
| NormalizedEmail | Chave obrigatória normalizada pelo Identity, com collation binária e índice único UX_AspNetUsers_NormalizedEmail. Capacidade conforme o mapeamento de 256 unidades do Identity. |
| UserName / NormalizedUserName | Identificador interno derivado de Id em formato compacto. |
| PasswordHash | Hash produzido pelo Identity no ato de gravação a partir da senha original. Retenção apenas do hash. |
| Metadados do Identity | Campos e tabelas auxiliares gerados pelo modelo de usuários do Identity na versão escolhida. |

A conta e suas estruturas auxiliares pertencem à mesma migração aditiva. O cadastro não cria vínculos com categorias nem transações.

## Transições e invariantes

1. **Recebido.** A API mapeia os campos e chama a Application. A senha transita apenas durante a requisição, da entrada ao hasher do Identity.
2. **Rejeitado.** Campo inválido encerra o caso de uso antes da gravação. Duplicidade detectada no store ou no índice único recebe o mesmo resultado de negócio. A conta previamente existente é preservada.
3. **Criado.** A gravação bem-sucedida confirma uma única conta e devolve um identificador. A persistência arbitra cadastros simultâneos.
4. **Falha inesperada.** A API devolve erro genérico e mantém detalhes internos restritos aos mecanismos de diagnóstico. Corpo da requisição, senha, hash e demais valores dos campos não integram as mensagens de diagnóstico do cadastro.
