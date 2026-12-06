# Pesquisa do cadastro de usuário

## Identity, dependência e migração

**Decisão** · Usar AddIdentityCore com AddEntityFrameworkStores na composição da Infrastructure. Adaptar FinanceNowDbContext para IdentityUserContext com usuário próprio e chave Guid. Chamar o mapeamento base antes das configurações existentes. Criar a conta via UserManager.CreateAsync com a senha original.

**Motivo** · O EF Core 11.0.0 e o SQL Server já existem. O store do Identity integra a gravação e o hash de senha. O usuário do Identity pertence à persistência e a porta da Application só trafega os dados necessários à criação e um resultado próprio. A migração no contexto existente simplifica a implantação e permite testar atualização e criação do banco com a mesma fixture.

**Alternativas avaliadas** · Um segundo DbContext criaria um segundo fluxo de migração. A persistência e o hash manuais duplicariam responsabilidades já cobertas pela stack solicitada. A API completa do Identity incluiria fluxos de autenticação fora do escopo.

A referência fornecida identifica um commit do SDK. O artefato publicado para o projeto é Microsoft.AspNetCore.Identity.EntityFrameworkCore 11.0.0, que declara suporte a net11.0 e depende de EF Core Relational 11.0.0 ou posterior. Ele está ausente da referência atual da Infrastructure. A justificativa para solicitar a instalação é habilitar o store relacional oficial do Identity no contexto existente. Solicitar autorização explícita antes da inclusão ou do download. [Commit indicado](https://github.com/dotnet/dotnet/commit/297acf930fb0f5c07fd4e51d78e521b4ad2e5d1f) · [Pacote oficial](https://www.nuget.org/packages/Microsoft.AspNetCore.Identity.EntityFrameworkCore/11.0.0) · [Modelo do Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0#model-generic-types)

## Identidade, e-mail e concorrência

**Decisão** · Usar o Guid também para gerar um UserName opaco. Preservar o e-mail aceito e usar NormalizedEmail como chave de comparação. A consulta do Identity e a chave gravada e indexada no SQL Server compartilham a mesma normalização em NFC seguida de caixa invariante. Configurar coluna obrigatória e índice único com nome estável UX_AspNetUsers_NormalizedEmail e collation binária no SQL Server. Configurar RequireUniqueEmail como true para validação prévia e usar a restrição única para arbitrar a disputa.

**Motivo** · A caixa do endereço completo determina equivalência conforme a especificação. A collation binária sobre a chave normalizada preserva acentos e evita outras equivalências implícitas do banco. Um nome de usuário opaco isola o formato do e-mail da política de caracteres de UserName.

**Alternativas avaliadas** · Somente consulta prévia permite que requisições concorrentes avancem juntas. Vincular UserName ao e-mail adicionaria restrições ao formato de entrada. Uma collation insensível a acentos confundiria endereços distintos. [Modelagem do Identity](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/customize-identity-model?view=aspnetcore-10.0#model-generic-types)

## Validação e proteção das credenciais

**Decisão** · Validar regras de cadastro na Application. Contar pontos de código Unicode para comprimento do e-mail e da senha e contar letras dos nomes após NFC. Para comparar nomes na senha, usar cópias com decomposição canônica, remoção de marcas diacríticas e caixa invariante. Configurar os validadores internos do Identity de forma compatível com a política da Application e testar o caminho completo, inclusive categorias Unicode. Preservar a senha original para o hash.

**Motivo** · A política distingue maiúsculas, minúsculas, algarismos e pontuação ou símbolos. A comparação sem acento serve à regra dos nomes na senha. O e-mail passa por validação sintática. A parte local usa o formato de segmentos separados por ponto, com caracteres de dot-atom e letras, marcas de composição e algarismos internacionais. Os rótulos do domínio seguem FR-005.

**Alternativas avaliadas** · As opções padrão de senha do Identity sozinhas deixam lacunas nas regras de comprimento, espaços e nomes. Consultas DNS ou confirmação de posse introduziriam dependências externas além da validação estrutural prevista. [UserManager](https://github.com/dotnet/aspnetcore/blob/main/src/Identity/Extensions.Core/src/UserManager.cs) · [Formato de endereço, RFC 5322 §3.4.1](https://www.rfc-editor.org/rfc/rfc5322.html#section-3.4.1) · [Endereços internacionalizados, RFC 6531 §3.3](https://www.rfc-editor.org/rfc/rfc6531.html#section-3.3)

## Numeração brasileira

**Decisão** · Aceitar um valor textual canônico com +55, DDD de dois dígitos presente no PGCN e nove dígitos locais. Validar estruturalmente a faixa de Serviço Móvel Pessoal terrestre. Na referência vigente consultada em 23/11/2026, os prefixos são 7, 8 e 9, com exclusão de 700. O art. 22 da Resolução 777 tem vigência indicada para 01/03/2027 e prevê 8 e 9 para SMP terrestre. Manter a lista de DDDs e a regra de prefixos em um único ponto com referência datada para revisão quando a fonte mudar.

**Motivo** · A validação estrutural requer o plano oficial. A existência de uma linha individual ou a posse do número é outra verificação.

**Alternativas avaliadas** · Conferir só a quantidade de dígitos aceitaria códigos incompatíveis. Uma consulta externa por cadastro acrescentaria disponibilidade e latência sem ser necessária à validação estrutural. [Anatel, Resolução 749, art. 12 e PGCN](https://informacoes.anatel.gov.br/legislacao/resolucoes/2022/1641-resolucao-749) · [Anatel, Resolução 777, art. 22 e nota de vigência](https://informacoes.anatel.gov.br/legislacao/resolucoes/2024/2022-resolucao-777)

## Resultados e erros da API

**Decisão** · Retornar 201 com o identificador e Location do recurso criado. Traduzir falhas de negócio, inclusive duplicidade, para 400 com a extensão errors. O adaptador reconhece DuplicateEmail e violações SQL Server 2601/2627 somente quando correspondem ao índice específico do e-mail normalizado. As demais exceções fluem ao tratamento de 500 genérico. No cadastro, quando TryWriteAsync retornar false por incompatibilidade de Accept, escrever o mesmo Problem Details genérico com application/problem+json. Padronizar também erros de corpo e mídia do endpoint com Problem Details e mensagens controladas. Filtrar a mensagem do provedor nas falhas de cadastro, pois ela pode conter o valor da chave duplicada. Registrar somente metadados de diagnóstico.

**Motivo** · O contrato precisa identificar o campo rejeitado e proteger os dados de entrada. A API já usa AddProblemDetails e SafeExceptionHandler. Exercitar também os erros de leitura JSON, pois o ModelState pode conter informações do parser.

**Alternativas avaliadas** · 409 para duplicidade diverge do 400 de validação solicitado. Capturar toda DbUpdateException como duplicidade ocultaria falhas de armazenamento. [RFC 9457, §§3 e 5](https://www.rfc-editor.org/rfc/rfc9457.html)
