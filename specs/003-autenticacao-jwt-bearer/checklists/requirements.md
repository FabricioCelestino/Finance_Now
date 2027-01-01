# Checklist de qualidade da especificação — Autenticação com JWT Bearer

**Finalidade** — Verificar se o comportamento esperado está claro o suficiente para o planejamento.

**Criado em** — 2026-12-22

**Funcionalidade** — [Autenticação com JWT Bearer](../spec.md)

## Qualidade do conteúdo

- [x] O texto descreve o comportamento esperado sem prescrever bibliotecas, código ou interfaces técnicas.
- [x] As histórias explicam o valor do acesso autenticado e da proteção do histórico financeiro.
- [x] Os termos essenciais são explicados em linguagem acessível.
- [x] Todas as seções obrigatórias do modelo estão preenchidas.

## Completude dos requisitos

- [x] Não restam marcadores de esclarecimento.
- [x] Os requisitos distinguem condições de sucesso, rejeição e falha de forma verificável.
- [x] Cada resultado esperado tem uma medida ou um limite observável.
- [x] Os critérios de sucesso podem ser verificados independentemente da implementação.
- [x] Os cenários de aceitação descrevem a situação inicial, a ação e o resultado esperado.
- [x] Os casos de borda cobrem credenciais, validade, visibilidade dos dados e falhas inesperadas.
- [x] Estão definidos o escopo do acesso, a duração da sessão e as exclusões desta entrega.
- [x] As premissas e as dependências das funcionalidades 001 e 002 estão identificadas.

## Prontidão para o planejamento

- [x] Cada requisito funcional tem ao menos um cenário de aceitação ou caso de borda correspondente.
- [x] As histórias permitem testar separadamente os principais fluxos.
- [x] Os resultados mensuráveis cobrem os objetivos das histórias.
- [x] As decisões de implementação permanecem reservadas ao planejamento.

## Notas

A marcação registra a revisão dos requisitos. A validação do software ocorrerá durante a implementação.

**Primeira revisão** — A expressão “sem vencimento expirado” não separava um token sem prazo de outro já vencido. A regra “se adotada” deixava incerto qual modelo de acesso valeria para a funcionalidade 003. Faltava também um cenário para dois acessos válidos da mesma conta.

**Segunda revisão** — A tabela distingue ausência de vencimento e prazo vencido. A história 3 cobre acessos simultâneos. A história 2 e o SC-004 usam os mesmos quatro lançamentos. O FR-004 limita a recusa genérica ao login com campos válidos quanto ao formato. O SC-006 distingue endereços gerados pelo FinanceNow de credenciais recebidas indevidamente. A seção de premissas explicita a mudança proposta em relação à FR-012 da funcionalidade 001.

| Requisitos desta funcionalidade | Evidência de cobertura na especificação |
| --- | --- |
| FR-001 a FR-005 | História 1 e casos de borda de e-mail e senha. |
| FR-006 | História 3, inclusive o instante do vencimento e o segundo login. |
| FR-007 e FR-008 | História 2, cenário 1, e casos de credencial inválida, ambígua ou ausente. |
| FR-009 a FR-012 | História 2, cenários 2 a 5, e casos de titular informado e categoria incompatível. |
| FR-013 e FR-014 | Casos de conexão desprotegida, exposição de dados e indisponibilidade. |

A revisão considerou as orientações sobre [proteção de credenciais Bearer](https://www.rfc-editor.org/rfc/rfc6750.html#section-5.3), [origem, titular e destinatário](https://www.rfc-editor.org/rfc/rfc8725.html#section-3.8) e [limite de validade](https://www.rfc-editor.org/rfc/rfc7519.html#section-4.1.4). O prazo de 15 minutos é uma premissa de produto.
