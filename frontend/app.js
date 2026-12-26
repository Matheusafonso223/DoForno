const $ = seletor => document.querySelector(seletor)
const etapas = ['Na fila', 'Em preparo', 'Prontos', 'Entregues']
const acoes = ['Iniciar preparo', 'Marcar como pronto', 'Entregar']
const chave = 'forno-v1'
const precos = {
    "Calabresa": 40,
    "Marguerita": 45,
    "Quatro queijos": 50,
    "Frango com catupiry": 48
};
const pedidos = JSON.parse(localStorage.getItem(chave)) ?? [
  {id:1, nome:'Mesa 4', pizza:'Marguerita', qtd:1, etapa:2},
  {id:2, nome:'Balcão', pizza:'Calabresa', qtd:2, obs:'Sem cebola', etapa:1},
  {id:3, nome:'Mesa 7', pizza:'Quatro queijos', qtd:1, etapa:0},
  {id:4, nome:'Mesa 2', pizza:'Frango com catupiry', qtd:1, etapa:0}
]

function criar(tag, texto = '') {
  const elemento = document.createElement(tag)
  elemento.textContent = texto
  return elemento
}

function cartao(pedido) {
  const card = criar('article')
  card.append(criar('small', 'PEDIDO #' + pedido.id), criar('h3', pedido.nome),
    criar('div', pedido.qtd + ' × ' + pedido.pizza))
  if (pedido.obs) card.append(criar('p', pedido.obs))
const valorTotal = pedido.valor ??
    (precos[pedido.pizza] * pedido.qtd);

const preco = criar('div',
    valorTotal.toLocaleString('pt-BR', {
        style: 'currency',
        currency: 'BRL'
    })
);

preco.classList.add('preco-pedido');

card.append(preco);

  const botoes = criar('div')
  function mover(texto, passo) {
    const botao = criar('button', texto)
    botao.onclick = () => {
      pedido.etapa += passo
      if (pedido.etapa === 3) {
    pedido.dataEntrega = new Date().toDateString();
    pedido.valor = precos[pedido.pizza] * pedido.qtd;
} else {
    delete pedido.dataEntrega;
    delete pedido.valor;
}
      atualizar()
    }
    botoes.append(botao)
  }
  if (pedido.etapa > 0) mover('Voltar', -1)
  if (pedido.etapa < 3) mover(acoes[pedido.etapa], 1)
  card.append(botoes)
  return card
}

function atualizar() {
const fila = pedidos.filter(p => p.etapa === 0).length;
const preparo = pedidos.filter(p => p.etapa === 1).length;
const entregues = pedidos.filter(p => p.etapa === 3).length;

document.getElementById("totalFila").textContent = fila;

document.getElementById("totalPreparo").textContent = preparo;

document.getElementById("totalEntregues").textContent = entregues;
const hoje = new Date().toDateString();

const faturamento = pedidos
    .filter(p => p.etapa === 3 && p.dataEntrega === hoje)
    .reduce((total, p) => total + p.valor, 0);

document.getElementById("faturamento").textContent =
    faturamento.toLocaleString("pt-BR", {
        style: "currency",
        currency: "BRL"
    });

  localStorage.setItem(chave, JSON.stringify(pedidos))
  $('#quadro').replaceChildren()
  const ativos = pedidos.filter(p => p.etapa < 3)
  const pizzas = ativos.reduce((soma, p) => soma + p.qtd, 0)
  $('#resumo').textContent = 'Pedidos ativos: ' + ativos.length + ' • Pizzas: ' + pizzas
  etapas.forEach((nome, indice) => {
    const grupo = pedidos.filter(p => p.etapa === indice)
    const titulo = nome + ' (' + grupo.length + ')'
    if (indice === 3) {
      $('#historico').textContent = titulo
      $('#fim').replaceChildren(...grupo.map(cartao))
      return
    }
    const coluna = criar('div')
    coluna.append(criar('h2', titulo), ...grupo.map(cartao))
    if (!grupo.length) coluna.append(criar('p', 'Nenhum pedido'))
    $('#quadro').append(coluna)
  })
}

$('#novo').onclick = () => $('dialog').showModal()
$('#voltar').onclick = () => $('dialog').close()
$('form').onsubmit = evento => {
  evento.preventDefault()
  const dados = Object.fromEntries(new FormData(evento.target))
  pedidos.push({...dados, qtd:Number(dados.qtd), id:pedidos.length + 1, etapa:0})
  atualizar()
  evento.target.reset()
  $('dialog').close()
}
atualizar()
