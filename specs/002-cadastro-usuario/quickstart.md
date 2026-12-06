# Validação local do cadastro de usuário

Execute após implementar a feature. Confira o [contrato HTTP](contracts/openapi.yaml) e o [modelo de dados](data-model.md) para regras e formatos.

## Pré-requisitos

- SDK definido em global.json, SQL Server ou LocalDB e ferramenta dotnet-ef 11.0.0 do manifesto já disponível.
- Projeto restaurado e compilado após autorização explícita para a inclusão do pacote Microsoft.AspNetCore.Identity.EntityFrameworkCore. Qualquer instalação adicional requer autorização prévia e justificativa.
- ConnectionStrings__FinanceNow aponta para um banco local de desenvolvimento. A fixture usa ConnectionStrings__FinanceNowTests ou LocalDB no Windows e cria um banco temporário próprio.

## Iniciar a API

Exemplo de banco local descartável com autenticação integrada. Rode na raiz do repositório.

~~~powershell
$env:ConnectionStrings__FinanceNow = 'Server=(localdb)\MSSQLLocalDB;Database=FinanceNowCadastroLocal;Integrated Security=True;TrustServerCertificate=True'
dotnet ef database update --project Src/FinanceNow.Infrastructure --startup-project Src/FinanceNow.Api --context FinanceNowDbContext --no-build
dotnet run --project Src/FinanceNow.Api --no-restore --no-launch-profile -- --urls http://127.0.0.1:59313
~~~

## Validar os cenários HTTP

Em outro terminal, monte uma entrada de teste e gere um e-mail diferente a cada execução.

~~~powershell
$endpoint = 'http://127.0.0.1:59313/api/usuarios'
$sufixo = [Guid]::NewGuid().ToString('N').Substring(0, 8)
$cadastro = @{
    primeiroNome = 'Marina'
    sobrenome = 'Costa'
    telefoneCelular = '+5511987654321'
    email = "cadastro-$sufixo@example.com"
    senha = 'Vento!2026Cacto#7'
}
$cadastro | ConvertTo-Json -Compress | curl.exe -si $endpoint -H 'Content-Type: application/json' --data-binary '@-'
~~~

1. A primeira requisição retorna 201, corpo com id e Location no formato /api/usuarios/{id}.
2. Troque o e-mail da mesma requisição para maiúsculas, sem alterar o endereço, e reenvie. O resultado esperado é 400 com application/problem+json e errors.email.
3. Use um e-mail novo, troque o DDI para +1 e reenvie. O resultado esperado é 400 com errors.telefoneCelular. Corrija para +55 e reenvie os mesmos dados. O resultado esperado é 201.
4. Use outro e-mail novo e envie uma senha que contenha MARINA. O resultado esperado é 400 com errors.senha. A resposta apresenta a regra sem reproduzir a senha.

## Executar a suíte

~~~powershell
dotnet test --solution FinanceNow.sln --no-restore
~~~

Os testes unitários verificam regras e limites. Os testes integrados aplicam as migrações na fixture. Devem verificar que duas requisições concorrentes com o mesmo e-mail normalizado produzem um 201, um 400 e uma única conta. A suíte também verifica rejeição sem gravação, hash verificável e erro inesperado genérico em Development e Production.
