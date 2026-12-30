# DoForno 🍕
Cardápio digital para clientes e painel para acompanhar os pedidos de uma pizzaria, da fila até a entrega.

## Como executar
Requer o SDK do .NET 10 e o banco configurado (veja abaixo). Na raiz do projeto:

    dotnet run --project backend/DoForno.Api

Abra http://localhost:5169 no Chrome ou Edge e entre com a conta de administrador (veja Primeiro administrador). A API entrega o painel; abrir o index.html direto do disco não funciona.
Clique em Novo pedido, informe uma mesa, escolha a pizza e adicione. Avance o pedido até Entregues hoje. Use Voltar para corrigir uma mudança de etapa.
O painel se atualiza a cada 5 segundos. Use Ctrl+C no terminal para encerrar.

## Cardápio do cliente
Abra http://localhost:5169/cardapio. A página é pública, não exige login e mostra os produtos e preços do banco.

- Fotos e destaques: edite frontend/cardapio/visual.js. Um sabor sem foto usa a ilustração padrão.
- Produto indisponível: um produto ativo sem preço em nenhum tamanho ativo aparece como "Indisponível no momento".
- Produto fora do cardápio: um produto desativado não aparece.
- Descrição e ingredientes: aparecem quando cadastrados no banco. Sem ingredientes, a página orienta a consultar a equipe.

## Promoções
No painel, abra Promoções para cadastrar, editar, ativar e desativar. O desconto pode ser em porcentagem ou em reais, com início e término no horário de Brasília.

- O preço é calculado em um único lugar, CalculadoraDePrecos. O cardápio, o Xau e os pedidos usam esse resultado.
- Se uma pizza estiver em mais de uma promoção, vale o maior desconto. Elas não se somam.
- Descontos que zeram o preço são recusados. Se o preço da pizza baixar depois, o desconto que não servir mais é ignorado.
- O pedido guarda o preço do momento da criação. Mudar ou encerrar uma promoção não altera pedidos feitos.

## Xau, o assistente virtual
No cardápio, clique no mascote no canto inferior direito. O Xau recomenda pizzas pelo gosto, pelas restrições e pelo orçamento, e informa preços, ingredientes e promoções. Exemplo: "quero frango sem cebola por até 50 reais".

- Usa regras em C#, sem IA nem serviços externos. Produtos, preços e promoções vêm sempre do banco.
- Restrições nunca são ignoradas. Se nenhuma pizza atende, ele diz isso.
- Não garante a ausência de alérgenos: nesses casos, orienta a consultar a equipe.
- Não cria pedidos. A conversa fica só na aba do navegador e não é gravada no servidor.
- O limite é de 30 mensagens por minuto por endereço (configuração Assistente:MensagensPorMinuto).

Como uma mensagem é respondida, em backend/DoForno.Api/Services/Assistente:
1. LeitorDeCardapio reúne produtos, preços já com promoção e ingredientes.
2. IInterpretador transforma o texto em intenção e preferências. Hoje é o InterpretadorPorRegras; uma IA pode entrar aqui no futuro, sem mudar o restante.
3. Recomendador escolhe as pizzas.
4. Redator escreve a resposta.

Os ingredientes e as descrições cadastrados pela migration IngredientesDemonstrativos são dados de demonstração. Confira com as receitas reais antes de usar com clientes, e revise os campos ContemCarne, ContemLactose e Picante.

## Endereços da API
- /api/health mostra se a API está no ar.
- /openapi/v1.json traz a documentação OpenAPI.
- /api/painel traz os pedidos e os números do painel em uma resposta.
- /api/produtos lista o cardápio. O campo valor já inclui a promoção; valorOriginal traz o preço sem desconto. Com incluirIndisponiveis=true, traz também os produtos sem preço à venda.
- /api/promocoes lista, cadastra, edita, ativa e desativa promoções. Exige administrador.
- /api/assistente/mensagem (POST) conversa com o Xau. Devolva o campo contexto da resposta anterior em cada mensagem.
- /api/pedidos cria, lista, consulta, muda o status e cancela pedidos. O fluxo é NaFila, EmPreparo, Pronto e Entregue.
- /api/indicadores traz os números do dia e os totais.

- /api/auth/sessao, /api/auth/login e /api/auth/logout cuidam do acesso.

São públicos somente a página e os dados do cardápio, o Xau, a verificação de saúde, a sessão e o login. O restante exige administrador.
Envios (POST, PUT e PATCH) exigem o cabeçalho X-CSRF-TOKEN, com o valor obtido em /api/auth/sessao. A exceção é o Xau, que não usa a sessão nem altera dados.
A API só aceita acesso da própria máquina.

## Como configurar o banco
Requer MySQL 8.0 e um banco vazio chamado doforno, em utf8mb4. Use o PowerShell na raiz do projeto.

1. Execute backend/scripts/criar-usuario.sql no MySQL Workbench, como administrador, e guarde a senha gerada.
2. Grave a conexão no User Secrets, fora do repositório:

       powershell -ExecutionPolicy Bypass -File backend/scripts/configurar-conexao.ps1

3. Crie as tabelas e o cardápio inicial:

       cd backend/DoForno.Api
       dotnet tool restore
       dotnet ef database update

## Primeiro administrador
Não há cadastro público. Com as tabelas criadas, execute na raiz do projeto:

    dotnet run --project backend/DoForno.Api -- criar-admin

O comando pede o e-mail e a senha, que não aparece na tela. A senha precisa de 12 caracteres ou mais; uma frase longa funciona bem.
O mesmo comando cria outras contas. Se alguém perder a senha, crie uma conta com outro e-mail.

## Segurança
- Senhas são guardadas como hash PBKDF2 com sal, pelo ASP.NET Core Identity.
- A sessão usa cookie HttpOnly e SameSite=Strict. Dura até 12 horas ou até o navegador ser fechado.
- Cinco senhas erradas bloqueiam a conta por 10 minutos. Cada endereço pode tentar 10 logins por minuto.

## Como publicar
Gere a pasta com tudo o que a aplicação precisa, inclusive o frontend:

    dotnet publish backend/DoForno.Api -c Release -o publicacao

Copie a pasta para o servidor e inicie o DoForno.Api de dentro dela. O código-fonte não é necessário.

Antes de publicar em produção:
- Defina ASPNETCORE_ENVIRONMENT=Production e use HTTPS. Sem HTTPS, o login não funciona nesse modo.
- Informe a conexão em ConnectionStrings__DoForno, como variável de ambiente ou no cofre de segredos da hospedagem.
- Troque AllowedHosts pelo domínio do site.
- Atrás de um proxy, configure os cabeçalhos encaminhados (Forwarded Headers). Sem isso, todos os visitantes contam como um só endereço nos limites de login e do Xau.
- Guarde as chaves do Data Protection em local permanente e protegido. Sem isso, reiniciar o servidor pode encerrar as sessões.

## Como executar os testes

    dotnet test backend/DoForno.slnx

Os testes usam um banco SQLite temporário e não acessam o banco doforno.
Para rodá-los no MySQL, informe em DOFORNO_TESTES_MYSQL a conexão de um servidor de testes, com um usuário que possa criar e apagar bancos.

## Organização
- frontend/index.html contém o quadro e os formulários.
- frontend/style.css usa CSS Grid para exibir três colunas no computador e uma no celular.
- frontend/api.js faz a comunicação com a API.
- frontend/app.js desenha o quadro, atualiza os dados e envia as mudanças.
- frontend/promocoes.html e frontend/promocoes.js formam a página de promoções.
- frontend/comum.js traz as funções usadas em todas as páginas do painel.
- frontend/login.html e frontend/login.js formam a tela de login.
- frontend/cardapio/ contém a página do cliente, com HTML, CSS, JavaScript, imagens e fonte próprios. O Xau fica em xau.js e xau.css.
- frontend/assets/xau.png é o mascote original. O cardápio usa uma versão leve, em frontend/cardapio/img/xau-rosto.webp.
- frontend/assets/pizzas/ guarda as fotos originais das pizzas. O cardápio usa cópias em quatro tamanhos, em frontend/cardapio/img/pizzas/.
- backend/DoForno.Api contém a API em C# com ASP.NET Core e Entity Framework Core.
- backend/DoForno.Tests contém os testes automatizados.
- backend/scripts contém os scripts de configuração do banco.

## Créditos
- Foto do banner, do Wikimedia Commons: Jared Tarbell (CC BY 2.0). O link está no rodapé da página.
- Fonte Gelasio, sob a SIL Open Font License. A licença está em frontend/cardapio/fontes/OFL.txt.

## Limites
O cardápio é só para consulta: não há carrinho, pagamento nem pedido pelo cliente.
Projeto de estudo. O formulário cria pedidos com um sabor, embora a API aceite vários. Não há troca de senha pelo painel.
Os pedidos do protótipo antigo, salvos no navegador, não são usados nem apagados.
