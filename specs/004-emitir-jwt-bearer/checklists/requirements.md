# Checklist de qualidade da especificação — Emissão de token JWT Bearer

**Finalidade** — Verificar se a emissão está definida com precisão suficiente para o planejamento.

**Criado em** — 2026-12-23

**Funcionalidade** — [Emissão de token JWT Bearer](../spec.md)

## Qualidade do conteúdo

- [x] Os requisitos descrevem resultados observáveis, sem prescrever código, bibliotecas ou interfaces.
- [x] O texto explica por que a conta correta e a duração do acesso importam.
- [x] Os conceitos de credencial, titular e emissão autorizada estão em linguagem acessível.
- [x] Todas as seções obrigatórias do modelo foram preenchidas.

## Completude dos requisitos

- [x] Não restam marcadores de esclarecimento.
- [x] As condições de emissão e recusa são inequívocas e verificáveis.
- [x] Os critérios de sucesso têm limites ou quantidades observáveis.
- [x] Os critérios de sucesso independem das ferramentas escolhidas.
- [x] Os cenários informam a condição inicial, a ação e o resultado esperado.
- [x] Os casos de borda incluem a expiração exata, a troca de data e as falhas de emissão.
- [x] O escopo separa emissão, login e autorização de operações financeiras.
- [x] A origem da identidade e as demais premissas estão documentadas.

## Prontidão para o planejamento

- [x] Cada requisito funcional corresponde a um cenário ou caso de borda.
- [x] É possível verificar as histórias sem implementar o login.
- [x] Os critérios de sucesso medem os resultados das histórias.
- [x] A indicação técnica do solicitante está separada das regras de negócio.

## Notas

A marcação avalia a especificação. Os testes de software pertencem à fase de implementação.

**Restrição para o planejamento** — O solicitante indicou [Microsoft.AspNetCore.Authentication.JwtBearer](https://www.nuget.org/packages/Microsoft.AspNetCore.Authentication.JwtBearer). O pacote valida tokens recebidos. A emissão de um JWT assinado é uma responsabilidade separada. O planejamento deve prever a geração e verificar a compatibilidade do resultado com o pacote solicitado, inclusive no instante exato do vencimento. A [documentação da Microsoft sobre JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication) descreve essa distinção. O [limite de validade do JWT](https://www.rfc-editor.org/rfc/rfc7519.html#section-4.1.4) exclui o instante de expiração.

**Primeira revisão** — O FR-002 e o SC-001 limitavam a verificação às emissões “concluídas com sucesso”. Faltava exigir a entrega em todas as solicitações válidas com o emissor disponível. No caso “O solicitante tenta escolher outro prazo de validade”, o resultado permitia tanto a recusa quanto a emissão com o prazo fixo.

**Segunda revisão** — Os 16 critérios foram atendidos. O FR-002 e o SC-001 agora exigem uma credencial por solicitação válida quando o emissor está disponível. O prazo sugerido pelo solicitante não altera a emissão. A tabela da história 2 cobre as duas fronteiras da validade.

| Requisitos | Evidência na especificação |
| --- | --- |
| FR-001 e FR-002 | Histórias 1 e 3, inclusive as emissões simultâneas e a recusa sem confirmação. |
| FR-003 | História 1 e casos de conteúdo alterado e de assinatura indisponível. |
| FR-004 e FR-005 | História 2, mudança de dia e prazo diferente do estabelecido. |
| FR-006 | História 1, cenário 3, e SC-004. |
| FR-007 e FR-008 | História 3 e casos de falha e de inspeção dos registros de diagnóstico. |
