// Cadastro de promoções. Os preços com desconto são sempre calculados pela API.
const form = $('#formPromocao')
const situacoes = {
  Vigente: 'Valendo agora',
  Agendada: 'Agendada',
  Desativada: 'Desativada',
  Encerrada: 'Encerrada'
}

let promocoes = []
let editando = null   // Id da promoção aberta no formulário; null cria uma nova.
let salvando = false

// A API envia e recebe "2026-12-30T18:00", já no horário de Brasília.
const data = texto => new Date(texto + 'Z').toLocaleString('pt-BR',
  {timeZone: 'UTC', day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit'})

function emBrasilia(instante) {
  return instante.toLocaleString('sv-SE', {timeZone: 'America/Sao_Paulo'}).slice(0, 16).replace(' ', 'T')
}

/* Lista */

function cartao(promocao) {
  const card = criar('article')
  card.className = 'promocao'
  const situacao = criar('small', situacoes[promocao.situacao])
  situacao.className = 'situacao ' + promocao.situacao.toLowerCase()

  const desconto = promocao.tipoDesconto === 'Percentual'
    ? promocao.desconto.toLocaleString('pt-BR') + '% de desconto'
    : dinheiro(promocao.desconto) + ' de desconto'
  card.append(situacao, criar('h3', promocao.nome), criar('p', desconto),
    criar('p', 'De ' + data(promocao.inicio) + ' até ' + data(promocao.fim)))
  if (promocao.descricao) card.append(criar('p', 'Anotação: ' + promocao.descricao))

  const produtos = criar('ul')
  for (const produto of promocao.produtos) {
    for (const preco of produto.precos) {
      const item = criar('li')
      item.append(criar('span', produto.nome + ' (' + preco.tamanho + ')'),
        precoComDesconto(preco.valor, preco.valor < preco.valorOriginal ? preco.valorOriginal : null))
      produtos.append(item)
    }
    if (!produto.precos.length) produtos.append(criar('li', produto.nome + ' (sem preço)'))
  }

  const botoes = criar('div')
  const alternar = criar('button', promocao.ativa ? 'Desativar' : 'Ativar')
  alternar.setAttribute('aria-label', alternar.textContent + ' ' + promocao.nome)
  alternar.dataset.foco = promocao.id + '-alternar'
  alternar.onclick = () => definirAtiva(promocao, alternar)
  const editar = criar('button', 'Editar')
  editar.setAttribute('aria-label', 'Editar ' + promocao.nome)
  editar.dataset.foco = promocao.id + '-editar'
  editar.onclick = () => abrir(promocao)
  botoes.append(alternar, editar)
  card.append(produtos, botoes)
  return card
}

async function carregar() {
  try {
    promocoes = await api.promocoes()
    $('#conexao').hidden = true
  } catch (erro) {
    $('#conexao').textContent = 'Não foi possível carregar as promoções. ' + erro.message + ' Recarregue a página.'
    $('#conexao').hidden = false
    $('#resumo').textContent = ''
    return
  }
  const foco = document.activeElement?.dataset?.foco
  const vigentes = promocoes.filter(p => p.situacao === 'Vigente').length
  $('#resumo').textContent = promocoes.length
    ? 'Valendo agora: ' + vigentes + ' • Cadastradas: ' + promocoes.length +
      '. Se uma pizza estiver em mais de uma, vale o maior desconto.'
    : 'Nenhuma promoção cadastrada.'
  // Primeiro o que está valendo; no fim, o que já passou.
  const ordem = Object.keys(situacoes)
  $('#lista').replaceChildren(...promocoes
    .toSorted((a, b) => ordem.indexOf(a.situacao) - ordem.indexOf(b.situacao)).map(cartao))
  $('#lista').setAttribute('aria-busy', 'false')
  if (foco) $('[data-foco="' + foco + '"]')?.focus({preventScroll: true})
}

async function definirAtiva(promocao, botao) {
  botao.disabled = true
  try {
    await api.ativarPromocao(promocao.id, !promocao.ativa)
    avisar('Promoção “' + promocao.nome + '” ' + (promocao.ativa ? 'desativada.' : 'ativada.'))
  } catch (erro) {
    avisar(erro.message, 'erro')
  }
  botao.disabled = false
  botao.focus()
  await carregar()
}

/* Formulário */

function mostrarErro(texto = '') {
  $('#erroPromocao').textContent = texto
  $('#erroPromocao').hidden = !texto
}

function ajustarDesconto() {
  const percentual = form.tipoDesconto.value === 'Percentual'
  $('#rotuloDesconto').textContent = percentual ? 'Desconto (%)' : 'Desconto (R$)'
  form.desconto.max = percentual ? '99.99' : '99999.99'
}

async function listarProdutos(participantes) {
  const cardapio = (await api.produtosComIndisponiveis()).map(p => ({
    id: p.id, nome: p.nome, preco: p.precos.length ? Math.min(...p.precos.map(x => x.valorOriginal ?? x.valor)) : null
  }))
  // Um produto que saiu do cardápio continua na promoção até ser desmarcado.
  const foraDoCardapio = participantes.filter(p => !cardapio.some(c => c.id === p.id)).map(p => ({...p, preco: null}))
  $('#produtos').replaceChildren(...[...cardapio, ...foraDoCardapio].map(produto => {
    const rotulo = criar('label')
    rotulo.className = 'marcar'
    const caixa = criar('input')
    caixa.type = 'checkbox'
    caixa.name = 'produto'
    caixa.value = produto.id
    caixa.checked = participantes.some(p => p.id === produto.id)
    rotulo.append(caixa, produto.nome + (produto.preco === null ? ' • indisponível' : ' • ' + dinheiro(produto.preco)))
    return rotulo
  }))
}

async function abrir(promocao = null) {
  editando = promocao?.id ?? null
  form.reset()
  mostrarErro()
  $('#tituloPromocao').textContent = promocao ? 'Editar promoção' : 'Nova promoção'
  if (promocao) {
    for (const campo of ['nome', 'tipoDesconto', 'desconto']) form[campo].value = promocao[campo]
    form.descricao.value = promocao.descricao ?? ''
    form.inicio.value = promocao.inicio.slice(0, 16)
    form.fim.value = promocao.fim.slice(0, 16)
    form.ativa.checked = promocao.ativa
  } else {
    form.inicio.value = emBrasilia(new Date())
    form.fim.value = emBrasilia(new Date(Date.now() + 7 * 24 * 60 * 60 * 1000))
  }
  ajustarDesconto()
  $('#produtos').replaceChildren(criar('p', 'Carregando…'))
  $('#salvar').disabled = true
  $('#dialogoPromocao').showModal()
  try {
    await listarProdutos(promocao?.produtos ?? [])
    $('#salvar').disabled = false
  } catch (erro) {
    $('#produtos').replaceChildren()
    mostrarErro('Não foi possível carregar as pizzas. ' + erro.message + ' Feche e abra para tentar de novo.')
  }
}

form.onsubmit = async evento => {
  evento.preventDefault()
  if (salvando) return
  const produtoIds = [...form.querySelectorAll('[name=produto]:checked')].map(caixa => Number(caixa.value))
  if (!produtoIds.length) return mostrarErro('Escolha pelo menos uma pizza.')
  if (form.fim.value <= form.inicio.value) return mostrarErro('O término deve ser depois do início.')

  const dados = {
    nome: form.nome.value,
    descricao: form.descricao.value || null,
    tipoDesconto: form.tipoDesconto.value,
    desconto: Number(form.desconto.value),
    inicio: form.inicio.value,
    fim: form.fim.value,
    ativa: form.ativa.checked,
    produtoIds
  }
  salvando = true
  mostrarErro()
  $('#campos').disabled = $('#salvar').disabled = $('#voltar').disabled = true
  $('#salvar').textContent = 'Salvando…'
  try {
    const salva = await (editando ? api.editarPromocao(editando, dados) : api.criarPromocao(dados))
    $('#dialogoPromocao').close()
    avisar('Promoção “' + salva.nome + '” salva.')
  } catch (erro) {
    mostrarErro(erro.semConfirmacao
      ? erro.message + ' Não sabemos se a promoção foi salva. Feche e confira na lista antes de repetir.'
      : erro.message)
  }
  salvando = false
  $('#campos').disabled = $('#salvar').disabled = $('#voltar').disabled = false
  $('#salvar').textContent = 'Salvar'
  carregar()
}

form.tipoDesconto.onchange = ajustarDesconto
$('#nova').onclick = () => abrir()
$('#voltar').onclick = () => $('#dialogoPromocao').close()
$('#dialogoPromocao').oncancel = evento => { if (salvando) evento.preventDefault() }

$('#sair').onclick = async () => {
  $('#sair').disabled = true
  try {
    await api.sair()
    sessionStorage.removeItem('doforno-tentativa')
    location.replace('/login.html')
  } catch (erro) {
    if (erro.status === 401) return
    avisar('Não foi possível sair. ' + erro.message, 'erro')
    $('#sair').disabled = false
  }
}

// Ao voltar para a aba, mostra o que começou ou terminou nesse tempo.
document.addEventListener('visibilitychange', () => {
  if (!document.hidden && !$('#dialogoPromocao').open) carregar()
})
carregar()
