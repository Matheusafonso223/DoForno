# DoForno 2.0 🍕

Sistema web para pizzarias, com cardápio digital, assistente virtual para os clientes e painel de pedidos para a equipe.

O DoForno nasceu como um protótipo que guardava os pedidos no navegador. A versão 2.0 preservou a identidade visual e ganhou API em C#, banco de dados MySQL, login e testes automatizados. É um projeto de estudo.

## Sumário
- [Funcionalidades](#funcionalidades)
- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Xau, o assistente virtual](#xau-o-assistente-virtual)
- [Instalação](#instalação)
- [Testes automatizados](#testes-automatizados)
- [API](#api)
- [Segurança](#segurança)
- [Publicação em servidor](#publicação-em-servidor)
- [Limites atuais](#limites-atuais)
- [Autor](#autor)

## Funcionalidades

**Para os clientes**, em `/cardapio`:
- Cardápio responsivo, com destaques, categorias, busca por sabor e detalhes de cada pizza.
- Preço promocional ao lado do original riscado.
- Conversa com o Xau, que recomenda pizzas por gosto, restrição e orçamento.

**Para a equipe**, no painel com login:
- Quadro de pedidos com o fluxo Na fila → Em preparo → Pronto → Entregue, além de voltar uma etapa e cancelar.
- Indicadores do dia, incluindo o faturamento dos pedidos entregues.
- Atualização automática a cada 5 segundos, com aviso quando outra pessoa já alterou o pedido.
- Promoções em porcentagem ou em reais, com início e término.

**Regras de negócio:**
- O preço fica congelado no momento do pedido. Mudar o cardápio ou uma promoção não altera pedidos feitos.
- Repetir um envio após uma falha de conexão não duplica o pedido (idempotência).
- Se uma pizza estiver em mais de uma promoção, vale o maior desconto. Descontos que zeram o preço são recusados.

## Tecnologias

| Área | Tecnologias |
|---|---|
| Backend | C#, .NET 10, ASP.NET Core Web API |
| Dados | MySQL 8.0, Entity Framework Core 10 |
| Segurança | ASP.NET Core Identity |
| Frontend | HTML, CSS e JavaScript puro, sem frameworks |
| Testes | xUnit, WebApplicationFactory, SQLite |
| Documentação da API | OpenAPI |

## Arquitetura

A própria API entrega as páginas, então o sistema inteiro roda em um só processo.

```mermaid
flowchart LR
    Cliente[Cardápio e Xau] --> Controllers
    Equipe[Painel da equipe] -->|sessão de administrador| Controllers
    Controllers --> Services
    Services --> Models[Models: regras do pedido]
    Services --> EF[Entity Framework Core]
    EF --> MySQL[(MySQL)]
```

```
backend/
├─ DoForno.Api/
│  ├─ Controllers/     recebem as requisições e devolvem as respostas
│  ├─ Services/        regras de negócio; o Xau fica em Services/Assistente
│  ├─ Models/          entidades, como Pedido, Produto e Promocao
│  ├─ DTOs/            formato dos dados que entram e saem da API
│  ├─ Data/            acesso ao banco, configurações das tabelas e migrations
│  ├─ Seguranca/       login, cookies, CSRF e limites de tentativas
│  ├─ Errors/          respostas de erro padronizadas
│  └─ Administracao/   comando que cria administradores
├─ DoForno.Tests/      testes automatizados
└─ scripts/            configuração do banco
frontend/
├─ cardapio/           página pública do cliente e o Xau
├─ assets/             imagens originais
└─ *.html, *.js        login, pedidos e promoções
```

Duas decisões que orientam o código:
- **Preço em um só lugar.** A classe `CalculadoraDePrecos` aplica as promoções, e o cardápio, o Xau e os pedidos usam o mesmo resultado.
- **Status protegido.** A classe `Pedido` define os caminhos permitidos entre as etapas. Nenhuma outra parte do código altera o status diretamente.

## Xau, o assistente virtual

O Xau ajuda o cliente a escolher. Ele entende pedidos como:
- "Quero uma pizza de queijo"
- "Tenho apenas 40 reais"
- "Quero frango sem cebola por até 50 reais"
- "Surpreenda-me"

Ele funciona com **regras programadas em C#**, sem inteligência artificial e sem serviços externos ou pagos. Cada mensagem passa por quatro etapas:

1. `LeitorDeCardapio` busca no banco os produtos, ingredientes e preços já com promoção.
2. `IInterpretador` transforma o texto em intenção, preferências, restrições e orçamento.
3. `Recomendador` escolhe as pizzas sem ignorar nenhuma restrição.
4. `Redator` escreve a resposta e sugere os próximos botões.

O interpretador é uma interface: uma IA pode substituí-lo no futuro sem mudar as recomendações nem os preços, que continuam vindo do banco.

O Xau não cria pedidos, não garante a ausência de alérgenos e não grava a conversa no servidor. Quando falta informação, orienta o cliente a consultar a equipe.

## Instalação

**Requisitos:** [SDK do .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0), MySQL 8.0 e Git. As instruções usam o Windows com PowerShell.

1. Baixe o projeto:

   ```powershell
   git clone https://github.com/Matheusafonso223/DoForno.git
   cd DoForno
   ```

2. No MySQL Workbench, conectado como administrador, crie o banco:

   ```sql
   CREATE DATABASE doforno CHARACTER SET utf8mb4;
   ```

3. Ainda no Workbench, execute o script `backend/scripts/criar-usuario.sql`. Ele cria um usuário com acesso somente ao banco `doforno`. Guarde a senha gerada, porque ela não aparece de novo.

4. Grave a conexão no User Secrets, fora do repositório. O comando pede a senha do passo anterior:

   ```powershell
   powershell -ExecutionPolicy Bypass -File backend/scripts/configurar-conexao.ps1
   ```

5. Crie as tabelas e o cardápio inicial:

   ```powershell
   cd backend/DoForno.Api
   dotnet tool restore
   dotnet ef database update
   ```

6. Crie o primeiro administrador. A senha precisa de 12 caracteres ou mais e não aparece enquanto você digita:

   ```powershell
   dotnet run -- criar-admin
   ```

7. Inicie o sistema:

   ```powershell
   dotnet run
   ```

| Página | Endereço |
|---|---|
| Cardápio | http://localhost:5169/cardapio |
| Painel da equipe | http://localhost:5169 |

Os ingredientes e as descrições que vêm no banco são demonstrativos. Confira com as receitas reais antes de atender clientes.

Para trocar as fotos ou os destaques, edite `frontend/cardapio/visual.js`.

## Testes automatizados

Na raiz do projeto:

```powershell
dotnet test backend/DoForno.slnx
```

São 278 testes. Eles cobrem pedidos, preços, promoções, autenticação, permissões, cardápio e as conversas com o Xau. Usam um banco SQLite temporário e nunca acessam o banco `doforno`.

Para rodar os mesmos testes no MySQL, informe na variável `DOFORNO_TESTES_MYSQL` a conexão de um servidor de testes. O usuário precisa poder criar e apagar bancos.

## API

Com o sistema em execução, a documentação OpenAPI fica em http://localhost:5169/openapi/v1.json.

| Endereço | Função | Acesso |
|---|---|---|
| `/api/produtos` | Cardápio com preços atuais | Público |
| `/api/assistente/mensagem` | Conversa com o Xau | Público |
| `/api/health` | Verifica se a API está no ar | Público |
| `/api/auth` | Sessão, login e saída | Público, exceto a saída |
| `/api/pedidos` | Criação, consulta e mudança de status | Administrador |
| `/api/promocoes` | Cadastro de promoções | Administrador |
| `/api/painel` e `/api/indicadores` | Dados do painel | Administrador |

Envios exigem o cabeçalho `X-CSRF-TOKEN`, obtido em `/api/auth/sessao`. A exceção é o Xau, que não altera dados.

## Segurança

- Tudo exige administrador, exceto o que foi liberado de propósito. Um endpoint novo já nasce protegido.
- As senhas são guardadas como hash PBKDF2 com sal.
- A sessão usa cookie HttpOnly e SameSite=Strict e dura até 12 horas.
- Cinco senhas erradas bloqueiam a conta por 10 minutos. Há também limite de tentativas por endereço.
- Não existe cadastro público de administradores.
- Nenhuma credencial fica no repositório.

## Publicação em servidor

```powershell
dotnet publish backend/DoForno.Api -c Release -o publicacao
```

A pasta gerada já inclui o frontend e funciona sem o código-fonte. No servidor:

- Use HTTPS e defina `ASPNETCORE_ENVIRONMENT=Production`. Sem HTTPS, o login não funciona nesse modo.
- Informe a conexão na variável de ambiente `ConnectionStrings__DoForno`.
- Troque `AllowedHosts`, em `appsettings.json`, pelo domínio do site.
- Atrás de um proxy, configure os Forwarded Headers. Sem isso, todos os visitantes contam como um só endereço nos limites de tentativas.
- Guarde as chaves do Data Protection em local permanente e protegido, para que reiniciar o servidor não encerre as sessões.

## Limites atuais

- O cardápio é para consulta: não há carrinho, pagamento nem pedido feito pelo cliente.
- O formulário do painel cria pedidos com um sabor, embora a API aceite vários.
- Não há troca de senha pelo painel. Para recuperar o acesso, crie outra conta com o comando do passo 6.

## Autor

**Matheus Afonso Tavares**
GitHub: [@Matheusafonso223](https://github.com/Matheusafonso223)

## Créditos

- Foto do banner: Jared Tarbell, no Wikimedia Commons, sob a licença [CC BY 2.0](https://creativecommons.org/licenses/by/2.0/), recortada. O link da obra está no rodapé do cardápio.
- Fonte Gelasio, sob a [SIL Open Font License](frontend/cardapio/fontes/OFL.txt).
