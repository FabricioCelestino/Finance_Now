# Implementation Plan: Cadastro de usuário

**Feature**: 002-cadastro-usuario | **Branch Git**: main | **Date**: 2026-11-23 | **Spec**: [spec.md](spec.md)

## Summary

Aceitar o cadastro em POST /api/usuarios. A Application valida os dados e controla o caso de uso através de uma porta de persistência. A Infrastructure implementa essa porta com ASP.NET Core Identity e EF Core no SQL Server. A API confirma a criação com 201 e usa Problem Details conforme a RFC 9457 para erros. A entrega cobre a criação da conta. Login é fora do escopo.

## Technical Context

| Área | Decisão |
| --- | --- |
| Linguagem e runtime | C# e .NET 11, conforme Directory.Build.props e global.json. |
| Dependências | ASP.NET Core MVC e OpenAPI existentes. Dependência proposta para a Infrastructure: Microsoft.AspNetCore.Identity.EntityFrameworkCore 11.0.0, alinhada a EF Core 11.0.0. A inclusão e a restauração que a instalar exigem aprovação explícita e justificativa prévia. |
| Armazenamento | SQL Server e FinanceNowDbContext existentes. Migração aditiva com armazenamento de credencial do Identity e índice único do e-mail normalizado. |
| Testes | xUnit v3 e Microsoft Testing Platform existentes. Testes unitários e integração com a fábrica da API e banco SQL Server temporário já adotados. |
| Plataforma e tipo | API HTTP ASP.NET Core, com SQL Server LocalDB ou instância de teste configurada. |
| Desempenho | Uma criação persistente por cadastro bem-sucedido. Validações locais antes da operação de gravação. A especificação não fixa uma meta de latência ou capacidade. |
| Escopo | Um fluxo público de cadastro, cinco campos, uma conta por e-mail normalizado e retorno de validação por campo. |

## Constitution Check

A [constituição](../../.specify/memory/constitution.md) tem precedência integral. Aplicar os cinco princípios como critérios de aceitação do desenho e da implementação.

| Princípio | Evidência no desenho | Avaliação |
| --- | --- | --- |
| I. Limites | O controller traduz HTTP e delega ao caso de uso. DbContext, SQL Server e Identity ficam atrás da porta na Infrastructure. | Atende |
| II. Dependências | A Application declara e consome sua abstração de gravação e implementa a política do caso de uso. Toda a Application pode referenciar Domain, inclusive o fluxo de cadastro. Domain é o único projeto que a Application referencia. A Infrastructure implementa a porta e registra o adaptador. Program compõe os serviços. | Atende |
| III. Contrato | DTOs dedicados e erros RFC 9457. Dados inválidos e e-mail duplicado retornam 400 sem criar conta. Falha inesperada retorna 500 genérico. | Atende |
| IV. Testes | A suíte completa do cadastro é escrita antes do código de produção. Os testes cobrem FR-001 a FR-010 e SC-001 a SC-004, com limites, falhas e concorrência. | Atende |
| V. SOLID e Clean Code | Regras puras, orquestração da Application, tradução HTTP e armazenamento são responsabilidades separadas. O fluxo reaproveita a composição, o tratamento de erros e os testes da solução. | Atende |

## Project Structure

### Documentation (this feature)

- [Pesquisa e decisões](research.md)
- [Modelo de dados](data-model.md)
- [Contrato OpenAPI](contracts/openapi.yaml)
- [Validação local](quickstart.md)

### Source Code (repository root)

| Área | Caminho previsto e responsabilidade |
| --- | --- |
| API | Src/FinanceNow.Api/Controllers e Contracts/Users para rota e DTOs. Errors e Program.cs para integração ao tratamento e OpenAPI existentes. |
| Application | Src/FinanceNow.Application/Users para comando, validação e handler. Abstractions para a porta de gravação e seu resultado. |
| Infrastructure | Src/FinanceNow.Infrastructure/Persistence para o tipo de usuário do Identity, adaptador, mapeamento e migração. DependencyInjection.cs registra os serviços no ponto de composição. |
| Testes | Tests/FinanceNow.UnitTests/Application/Users e Tests/FinanceNow.Api.IntegrationTests/Users. Reutilizar a fixture do SQL Server para verificar persistência e regressões. |

## Fases de implementação em TDD

1. **Red.** Escrever toda a suíte prevista abaixo antes de alterar código de produção. Começar os testes HTTP através de JSON para observar as falhas contra a API atual. Se os unitários dependerem de assinaturas futuras, escrevê-los na mesma etapa e confirmar sua falha comportamental assim que as assinaturas mínimas existirem.
2. **Green.** Implementar as regras e a porta da Application e preparar os DTOs da API. Integrar o store do Identity ao SQL Server após a aprovação explícita do pacote, solicitada com motivo e versão antes da inclusão ou restauração. Conferir a migração e aplicá-la ao banco temporário da fixture. Em seguida, registrar o handler e ativar a rota para os testes HTTP contra o provedor real.
3. **Refactor.** Remover duplicação sem alterar o contrato. Rodar a suíte da solução e verificar o OpenAPI publicado contra o contrato e a atualização de um banco já migrado.

| Cobertura de aceitação escrita na fase Red | Verificação planejada |
| --- | --- |
| FR-001 a FR-003 | Cada campo ausente, nulo, vazio e em branco. Para cada nome, 1/30/31 letras, acentos compostos e decompostos, dígito, pontuação e espaço. Rejeição antes de chamar a porta. |
| FR-004 | Celular válido, DDI ausente ou estrangeiro, DDD ausente ou inválido, 8/9/10 dígitos locais, caracteres indevidos, prefixos permitidos e prefixos fora do SMP terrestre. |
| FR-005 | E-mail com 50/51 caracteres, incluindo um caso positivo de 50 pontos de código com caractere suplementar. Testar espaços, parte local ausente, ponto inicial/final/duplo, mais de um arroba e rótulos de domínio ausentes, vazios ou malformados. |
| FR-006, SC-003 | Duplicata exata, por caixa e por equivalência canônica NFC. Endereços com e sem acento continuam distintos. Teste direto do índice real e teste HTTP concorrente com escopos separados, sincronizados para disputar a inserção após a verificação prévia. Um 201, um 400 e uma única conta para o e-mail. |
| FR-007 e FR-008 | Senha com 14/15/25/26 caracteres, ausência isolada de cada classe, espaços em branco, primeiro nome e sobrenome em testes distintos com diferenças de acento e caixa. Incluir um caso positivo com algarismo arábico-índico como único algarismo. |
| FR-009, SC-001 | 201, DTO e Location consistentes, conta criada uma única vez, hash verificável pelo Identity com a senha original. |
| FR-010, SC-002, SC-004 | 400 com chave de campo e regra para os casos da coluna *Casos rejeitados*, inclusive e-mail duplicado. Verificar também 400 para corpo inválido e 415 para tipo de mídia incompatível. Nenhum cadastro nas rejeições. Corrigir a entrada e repetir com sucesso. |
| Erros e regressão | Simular falha inesperada em Development e Production. Verificar 500 genérico com application/problem+json para cabeçalhos Accept compatíveis e incompatíveis. Confirmar que outra restrição do banco não é tratada como duplicidade de e-mail e que respostas e logs de cadastro excluem credenciais e dados de entrada. Verificar migração inicial e atualização sobre o esquema de transações. |
