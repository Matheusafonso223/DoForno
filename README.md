# Forno 🍕
Painel responsivo para acompanhar pedidos de uma pizzaria, da fila até a entrega.

## Como testar
Abra frontend/index.html no Chrome ou Edge. Quatro pedidos fictícios aparecem no primeiro acesso.
Clique em Novo pedido, informe uma mesa, selecione o sabor e adicione duas pizzas.
Avance o pedido até Entregues, recarregue a página e abra o histórico. Use Voltar para corrigir uma mudança de etapa.

## Organização
- frontend/index.html contém o formulário e o quadro.
- frontend/style.css usa CSS Grid para exibir três colunas no computador e uma no celular.
- frontend/app.js mantém uma lista de pedidos. A função atualizar salva a lista no localStorage e recria as colunas com filter. O total de pizzas usa reduce.
- backend/ está reservada para a futura API.

## Limites
Protótipo de estudo com um sabor por pedido. Os dados ficam no navegador e podem se perder ao limpar o armazenamento. Use dados fictícios e uma aba por vez. Não há sincronização entre dispositivos.

## Próxima melhoria
Criar um filtro de mesa que preserve o total geral e mostre somente os cartões correspondentes.
