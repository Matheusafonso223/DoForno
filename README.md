# DoForno 🍕
Painel responsivo para acompanhar pedidos de uma pizzaria, da fila até a entrega.

## Como testar
Abra frontend/index.html no Chrome ou Edge. Quatro pedidos fictícios aparecem no primeiro acesso.
Clique em Novo pedido, informe uma mesa, selecione o sabor e adicione duas pizzas.
Avance o pedido até Entregues, recarregue a página e abra o histórico. Use Voltar para corrigir uma mudança de etapa.

## Como executar a API
Com o SDK do .NET 10 instalado, execute na raiz do projeto:

    dotnet run --project backend/DoForno.Api

- http://localhost:5169/api/health mostra se a API está no ar.
- http://localhost:5169/openapi/v1.json traz a documentação OpenAPI.
- http://localhost:5169/api/produtos lista o cardápio. Requer o banco configurado.
- /api/pedidos cria, lista, consulta, muda o status e cancela pedidos. O fluxo é NaFila, EmPreparo, Pronto e Entregue.
- /api/indicadores traz os números do painel.

A API ainda não tem login. Execute-a somente na sua máquina.

## Como configurar o banco
Requer MySQL 8.0 e um banco vazio chamado doforno, em utf8mb4. Use o PowerShell na raiz do projeto.

1. Execute backend/scripts/criar-usuario.sql no MySQL Workbench, como administrador, e guarde a senha gerada.
2. Grave a conexão no User Secrets, fora do repositório:

       powershell -ExecutionPolicy Bypass -File backend/scripts/configurar-conexao.ps1

3. Crie as tabelas e o cardápio inicial:

       cd backend/DoForno.Api
       dotnet tool restore
       dotnet ef database update

## Como executar os testes

    dotnet test backend/DoForno.slnx

Os testes usam um banco SQLite temporário e não acessam o banco doforno.
Para rodá-los no MySQL, informe em DOFORNO_TESTES_MYSQL a conexão de um servidor de testes, com um usuário que possa criar e apagar bancos.

## Organização
- frontend/index.html contém o formulário e o quadro.
- frontend/style.css usa CSS Grid para exibir três colunas no computador e uma no celular.
- frontend/app.js mantém uma lista de pedidos. A função atualizar salva a lista no localStorage e recria as colunas com filter. O total de pizzas usa reduce.
- backend/ contém a API em C# com ASP.NET Core. O painel ainda não a utiliza.

## Limites
Protótipo de estudo com um sabor por pedido. Os dados ficam no navegador e podem se perder ao limpar o armazenamento. Use dados fictícios e uma aba por vez. Não há sincronização entre dispositivos.

## Próxima melhoria
Criar um filtro de mesa que preserve o total geral e mostre somente os cartões correspondentes.
