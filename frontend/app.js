const etapas = [
  {status: 'NaFila', nome: 'Na fila', acao: 'Iniciar preparo'},
  {status: 'EmPreparo', nome: 'Em preparo', acao: 'Marcar como pronto'},
  {status: 'Pronto', nome: 'Prontos', acao: 'Entregar'},
  {status: 'Entregue', nome: 'Entregues hoje'}
]
const intervalo = 5000

// Os pedidos do protótipo continuam no localStorage, na chave 'forno-v1'.
// Esta versão não lê, não altera e não apaga esses dados.

let painel = null            // Última resposta de GET /api/painel.
let atualizadoEm = null
const ocupados = new Set()   // Pedidos com uma mudança sendo enviada.

/* Quadro */

function cartao(pedido) {
  const etapa = etapas.findIndex(e => e.status === pedido.status)
  const ocupado = ocupados.has(pedido.id)
  const card = criar('article')
  card.setAttribute('aria-busy', ocupado)

  function botao(texto, nome, aoClicar) {
    const elemento = criar('button', texto)
    elemento.dataset.foco = pedido.id + '-' + nome
    elemento.disabled = ocupado
    elemento.onclick = aoClicar
    return elemento
  }

  const topo = criar('div')
  topo.append(criar('small', 'PEDIDO #' + pedido.id))
  if (pedido.status !== 'Entregue') {
    const cancelar = botao('Cancelar', 'cancelar', () => confirmarCancelamento(pedido))
    cancelar.className = 'cancelar'
    cancelar.setAttribute('aria-label', 'Cancelar pedido ' + pedido.id)
    topo.append(cancelar)
  }
  card.append(topo, criar('h3', pedido.identificacao),
    ...pedido.itens.map(item => criar('div', item.quantidade + ' × ' + item.produto)))
  if (pedido.observacao) card.append(criar('p', pedido.observacao))

  const preco = criar('div', dinheiro(pedido.valorTotal))
  preco.classList.add('preco-pedido')
  card.append(preco)

  const botoes = criar('div')
  if (etapa > 0) {
    const voltar = botao('Voltar', 'voltar', () => mover(pedido, etapas[etapa - 1]))
    voltar.className = 'voltar'
    botoes.append(voltar)
  }
  if (etapa < 3) {
    botoes.append(botao(ocupado ? 'Salvando…' : etapas[etapa].acao, 'avancar',
      () => mover(pedido, etapas[etapa + 1])))
  }
  card.append(botoes)
  return card
}

function desenhar() {
  // Redesenhar troca os botões; o foco volta para o mesmo, para quem usa teclado.
  const foco = document.activeElement?.dataset?.foco

  $('#totalFila').textContent = painel.naFila
  $('#totalPreparo').textContent = painel.emPreparo
  $('#totalEntregues').textContent = painel.entreguesHoje
  $('#faturamento').textContent = dinheiro(painel.faturamentoHoje)

  const ativos = painel.pedidos.filter(p => p.status !== 'Entregue')
  const pizzas = ativos.flatMap(p => p.itens).reduce((soma, item) => soma + item.quantidade, 0)
  $('#resumo').textContent = 'Pedidos ativos: ' + ativos.length + ' • Pizzas: ' + pizzas

  $('#quadro').replaceChildren()
  $('#quadro').setAttribute('aria-busy', 'false')
  etapas.forEach(({status, nome}) => {
    const grupo = painel.pedidos.filter(p => p.status === status)
    const titulo = nome + ' (' + grupo.length + ')'
    if (status === 'Entregue') {
      $('#historico').textContent = titulo
      $('#fim').replaceChildren(...grupo.map(cartao))
      return
    }
    const coluna = criar('div')
    coluna.append(criar('h2', titulo), ...grupo.map(cartao))
    if (!grupo.length) coluna.append(criar('p', 'Nenhum pedido'))
    $('#quadro').append(coluna)
  })

  if (foco) $('[data-foco="' + foco + '"]')?.focus({preventScroll: true})
}

/* Atualização automática */

let buscando = false
let buscarDeNovo = false
let agendada
let mudancas = 0   // Aumenta a cada envio, para descartar uma busca que começou antes dele.

async function atualizar() {
  clearTimeout(agendada)
  if (buscando) {
    buscarDeNovo = true   // Nunca há duas buscas ao mesmo tempo.
    return
  }
  buscando = true
  const mudancasAntes = mudancas
  try {
    const novo = await api.painel()
    if (mudancas === mudancasAntes) {
      const mudou = JSON.stringify(novo) !== JSON.stringify(painel)
      painel = novo
      atualizadoEm = new Date()
      if (mudou) desenhar()
    }
    $('#conexao').hidden = true
  } catch (erro) {
    mostrarFalha(erro)
  }
  buscando = false
  if (buscarDeNovo) {
    buscarDeNovo = false
    return atualizar()
  }
  // A próxima só é marcada depois que esta termina.
  agendada = setTimeout(atualizar, intervalo)
}

function mostrarFalha(erro) {
  const situacao = atualizadoEm
    ? ' O quadro mostra os dados das ' + atualizadoEm.toLocaleTimeString('pt-BR') + '.'
    : ''
  const texto = erro.message + situacao + ' Tentando de novo automaticamente.'
  if ($('#conexao').textContent !== texto) $('#conexao').textContent = texto
  $('#conexao').hidden = false
}

/* Mudança de status e cancelamento */

async function enviarMudanca(pedido, enviar, sucesso) {
  if (ocupados.has(pedido.id)) return
  ocupados.add(pedido.id)
  mudancas++
  desenhar()
  try {
    const salvo = await enviar()
    painel.pedidos = painel.pedidos.map(p => p.id === salvo.id ? salvo : p)
      .filter(p => p.status !== 'Cancelado')
    avisar(sucesso)
  } catch (erro) {
    if (erro.status === 409) {
      avisar('O pedido #' + pedido.id + ' já foi alterado em outra tela. O quadro foi atualizado.', 'conflito')
    } else if (erro.semConfirmacao) {
      avisar(erro.message + ' Confira o pedido #' + pedido.id + ' antes de tentar de novo.', 'erro')
    } else {
      avisar(erro.message, 'erro')
    }
  }
  mudancas++
  // O cartão continua bloqueado até o quadro ter os dados novos.
  await atualizar()
  ocupados.delete(pedido.id)
  desenhar()
}

function mover(pedido, destino) {
  const nome = destino.status === 'Pronto' ? 'Pronto' : destino.status === 'Entregue' ? 'Entregue' : destino.nome
  return enviarMudanca(pedido,
    () => api.mudarStatus(pedido.id, pedido.status, destino.status),
    'Pedido #' + pedido.id + ': ' + nome + '.')
}

function confirmarCancelamento(pedido) {
  $('#textoCancelar').textContent =
    'O pedido #' + pedido.id + ' (' + pedido.identificacao + ') sairá do quadro. Não é possível desfazer.'
  $('#confirmarCancelar').onclick = () => {
    $('#dialogoCancelar').close()
    enviarMudanca(pedido, () => api.cancelar(pedido.id, pedido.status),
      'Pedido #' + pedido.id + ' cancelado.')
  }
  $('#dialogoCancelar').showModal()
}

/* Novo pedido */

// Cada pedido novo recebe uma chave. Se o envio ficar sem confirmação, a tentativa é guardada
// e reenviada com a mesma chave e os mesmos dados: a API devolve o pedido que já existir, sem
// duplicar. O sessionStorage mantém a tentativa mesmo se a página for recarregada.
const chaveTentativa = 'doforno-tentativa'
let tentativa = JSON.parse(sessionStorage.getItem(chaveTentativa))
let enviando = false
let precos = new Map()   // Preço de cada opção da lista de pizzas.

function guardarTentativa(nova) {
  tentativa = nova
  if (nova) sessionStorage.setItem(chaveTentativa, JSON.stringify(nova))
  else sessionStorage.removeItem(chaveTentativa)
}

function erroNoFormulario(texto = '') {
  $('#erroPedido').textContent = texto
  $('#erroPedido').hidden = !texto
}

function prepararFormulario() {
  const pendente = tentativa !== null
  // Com um envio sem confirmação, os dados não podem mudar: só repetir ou descartar.
  $('#campos').disabled = pendente || enviando
  $('#enviar').disabled = enviando || (!pendente && !$('#pizza').value)
  $('#enviar').textContent = enviando ? 'Enviando…' : pendente ? 'Tentar de novo' : 'Adicionar'
  $('#voltar').disabled = enviando
  $('#voltar').textContent = pendente && !enviando ? 'Descartar' : 'Cancelar'
}

// A lista não permite texto riscado; o preço com desconto aparece logo abaixo dela.
function mostrarPreco() {
  const preco = precos.get($('#pizza').value)
  $('#precoPizza').hidden = !preco?.promocao
  if (preco?.promocao) {
    $('#precoPizza').replaceChildren(preco.promocao + ': ', precoComDesconto(preco.valor, preco.valorOriginal))
  }
}

async function carregarProdutos() {
  const lista = $('#pizza')
  const escolhida = lista.value
  if (!lista.options.length) lista.append(new Option('Carregando…', ''))
  try {
    const produtos = await api.produtos()
    if (tentativa) return
    precos = new Map(produtos.flatMap(produto =>
      produto.precos.map(preco => [produto.id + '-' + preco.tamanhoId, preco])))
    const opcoes = produtos.flatMap(produto => produto.precos.map(preco => new Option(
      produto.nome + ' (' + preco.tamanho + ') • ' + dinheiro(preco.valor),
      produto.id + '-' + preco.tamanhoId)))
    lista.replaceChildren(...opcoes)
    if (opcoes.some(opcao => opcao.value === escolhida)) lista.value = escolhida
    mostrarPreco()
    if (!opcoes.length) erroNoFormulario('Nenhuma pizza disponível no cardápio.')
  } catch (erro) {
    if (tentativa) return
    lista.replaceChildren()
    erroNoFormulario('Não foi possível carregar o cardápio. ' + erro.message + ' Feche e abra para tentar de novo.')
  }
  prepararFormulario()
}

function abrirFormulario() {
  erroNoFormulario()
  if (tentativa) {
    const {pedido, pizza} = tentativa
    $('[name=nome]').value = pedido.identificacao
    $('[name=qtd]').value = pedido.itens[0].quantidade
    $('[name=obs]').value = pedido.observacao ?? ''
    $('#pizza').replaceChildren(new Option(pizza, ''))
    erroNoFormulario('O último envio não foi confirmado. Tente de novo: o pedido não será duplicado.')
  }
  mostrarPreco()
  prepararFormulario()
  $('#dialogoPedido').showModal()
  if (!tentativa) carregarProdutos()
}

async function enviarPedido(evento) {
  evento.preventDefault()
  if (enviando) return
  if (!tentativa) {
    const dados = Object.fromEntries(new FormData(evento.target))
    const [produtoId, tamanhoId] = dados.pizza.split('-').map(Number)
    guardarTentativa({
      chave: crypto.randomUUID(),
      pizza: $('#pizza').selectedOptions[0].textContent,
      valorEsperado: precos.get(dados.pizza).valor * Number(dados.qtd),
      pedido: {
        identificacao: dados.nome,
        observacao: dados.obs || null,
        itens: [{produtoId, tamanhoId, quantidade: Number(dados.qtd)}]
      }
    })
  }
  enviando = true
  erroNoFormulario()
  prepararFormulario()
  mudancas++
  try {
    const pedido = await api.criarPedido(tentativa.pedido, tentativa.chave)
    const {valorEsperado} = tentativa
    guardarTentativa(null)
    $('#formPedido').reset()
    $('#dialogoPedido').close()
    avisar('Pedido #' + pedido.id + ' adicionado.')
    // A promoção pode começar ou terminar com o formulário aberto. Vale o preço da API.
    if (valorEsperado !== undefined && Math.abs(pedido.valorTotal - valorEsperado) > 0.001) {
      avisar('O preço mudou enquanto o formulário estava aberto. O pedido #' + pedido.id +
        ' ficou em ' + dinheiro(pedido.valorTotal) + '. Avise o cliente.', 'conflito')
    }
  } catch (erro) {
    if (erro.semConfirmacao) {
      erroNoFormulario(erro.message + ' Não sabemos se o pedido foi registrado. ' +
        'Tente de novo: ele não será duplicado.')
      if (!$('#dialogoPedido').open) {
        avisar('O pedido não foi confirmado. Abra "Novo pedido" para tentar de novo.', 'conflito')
      }
    } else {
      // A API recusou, então nada foi gravado: libera a correção dos dados.
      guardarTentativa(null)
      erroNoFormulario(erro.message)
      if (!$('#pizza').value) carregarProdutos()
    }
  }
  enviando = false
  mudancas++
  prepararFormulario()
  atualizar()
}

function voltarDoFormulario() {
  if (tentativa) {
    guardarTentativa(null)
    $('#pizza').replaceChildren()
    avisar('Tentativa descartada. Confira no quadro se o pedido chegou a ser registrado.', 'conflito')
    atualizar()
  }
  $('#dialogoPedido').close()
}

/* Sessão */

async function sair() {
  $('#sair').disabled = true
  try {
    await api.sair()
    sessionStorage.removeItem(chaveTentativa)
    location.replace('/login.html')
  } catch (erro) {
    if (erro.status === 401) return   // A sessão já tinha acabado; api.js leva ao login.
    avisar('Não foi possível sair. ' + erro.message, 'erro')
    $('#sair').disabled = false
  }
}

/* Início */

$('#sair').onclick = sair
$('#novo').onclick = abrirFormulario
$('#voltar').onclick = voltarDoFormulario
$('#pizza').onchange = mostrarPreco
$('#formPedido').onsubmit = enviarPedido
$('#dialogoPedido').oncancel = evento => { if (enviando) evento.preventDefault() }
$('#manterPedido').onclick = () => $('#dialogoCancelar').close()

if (location.protocol === 'file:') {
  $('#novo').disabled = true
  $('#sair').hidden = true
  $('#resumo').textContent = ''
  $('#conexao').textContent = 'O painel agora funciona junto com a API. Inicie a API e abra http://localhost:5169.'
  $('#conexao').hidden = false
} else {
  // O navegador desacelera abas em segundo plano; ao voltar, atualiza na hora.
  document.addEventListener('visibilitychange', () => { if (!document.hidden) atualizar() })
  if (tentativa) avisar('Há um pedido sem confirmação. Abra "Novo pedido" para tentar de novo.', 'conflito')
  atualizar()
}
