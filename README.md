# DoForno 🍕
Painel responsivo para acompanhar pedidos de uma pizzaria, da fila até a entrega.

## Como executar
Requer o SDK do .NET 10 e o banco configurado (veja abaixo). Na raiz do projeto:

    dotnet run --project backend/DoForno.Api

Abra http://localhost:5169 no Chrome ou Edge. A API entrega o painel; abrir o index.html direto do disco não funciona mais.
Clique em Novo pedido, informe uma mesa, escolha a pizza e adicione. Avance o pedido até Entregues hoje. Use Voltar para corrigir uma mudança de etapa.
O painel se atualiza a cada 5 segundos. Use Ctrl+C no terminal para encerrar.

## Endereços da API
- /api/health mostra se a API está no ar.
- /openapi/v1.json traz a documentação OpenAPI.
- /api/painel traz os pedidos e os números do painel em uma resposta.
- /api/produtos lista o cardápio.
- /api/pedidos cria, lista, consulta, muda o status e cancela pedidos. O fluxo é NaFila, EmPreparo, Pronto e Entregue.
- /api/indicadores traz os números do dia e os totais.

A API ainda não tem login e só aceita acesso da própria máquina.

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
- frontend/index.html contém o quadro e os formulários.
- frontend/style.css usa CSS Grid para exibir três colunas no computador e uma no celular.
- frontend/api.js faz a comunicação com a API.
- frontend/app.js desenha o quadro, atualiza os dados e envia as mudanças.
- backend/DoForno.Api contém a API em C# com ASP.NET Core e Entity Framework Core.
- backend/DoForno.Tests contém os testes automatizados.
- backend/scripts contém os scripts de configuração do banco.

## Limites
Projeto de estudo. O formulário cria pedidos com um sabor, embora a API aceite vários. Não há login, e as promoções ainda não são aplicadas aos pedidos.
Os pedidos do protótipo antigo, salvos no navegador, não são usados nem apagados.

## Próxima melhoria
Criar um filtro de mesa que preserve o total geral e mostre somente os cartões correspondentes.
