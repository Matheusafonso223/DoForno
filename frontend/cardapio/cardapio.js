const $ = seletor => document.querySelector(seletor)

let produtos = []
let categoriaEscolhida = null   // null mostra todas.
let carregadoEm = 0

function criar(tag, classe = '', texto = '') {
  const elemento = document.createElement(tag)
  if (classe) elemento.className = classe
  elemento.textContent = texto
  return elemento
}

const dinheiro = valor => valor.toLocaleString('pt-BR', {style: 'currency', currency: 'BRL'})
const fatias = quantidade => quantidade + (quantidade === 1 ? ' fatia' : ' fatias')

// "Açaí" e "acai" ficam iguais, para a busca não depender de acentos.
const simplificar = texto => texto.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().trim()

/* Partes de um produto */

const disponivel = produto => produto.precos.length > 0

function preco(produto) {
  if (!disponivel(produto)) return criar('p', 'indisponivel', 'Indisponível no momento')
  const menor = produto.precos.reduce((a, b) => b.valor < a.valor ? b : a)
  const elemento = criar('p', 'preco')
  if (produto.precos.length > 1) elemento.append(criar('small', '', 'a partir de '))
  elemento.append(...valores(menor))
  return elemento
}

// O preço atual e, em promoção, o original riscado. O desconto é calculado pela API.
function valores({valor, valorOriginal}) {
  if (!valorOriginal) return [dinheiro(valor)]
  const original = criar('s', '', dinheiro(valorOriginal))
  original.setAttribute('aria-label', 'de ' + dinheiro(valorOriginal))
  return [original, ' ' + dinheiro(valor)]
}

// Sem descrição cadastrada, mostra só o que a API informa: tamanhos e fatias.
function resumo(produto) {
  if (produto.descricao) return produto.descricao
  return produto.precos.map(p => p.tamanho + ', ' + fatias(p.fatias)).join(' • ')
}

// "tamanhos" é a largura que a foto ocupa, contando a parte cortada pela moldura.
function imagem(produto, tamanhos) {
  const foto = fotos[simplificar(produto.nome)]
  const elemento = document.createElement('img')
  elemento.width = 1448
  elemento.height = 1086
  elemento.loading = 'lazy'
  elemento.decoding = 'async'
  const usarIlustracao = () => {
    elemento.onerror = null
    elemento.removeAttribute('srcset')
    elemento.src = '/cardapio/img/ilustracao.svg'
    elemento.alt = ''   // Decorativa: o nome do produto já está ao lado.
  }
  if (!foto) {
    usarIlustracao()
    return elemento
  }
  const base = '/cardapio/img/pizzas/' + foto.arquivo
  elemento.onerror = usarIlustracao
  elemento.alt = foto.descricao
  elemento.sizes = tamanhos
  // No celular, 960 pixels já ficam nítidos; a de 1448 pesa o triplo sem diferença visível.
  const celular = matchMedia('(max-width: 760px), (max-height: 500px)').matches
  const larguras = celular ? [480, 720, 960] : [480, 720, 960, 1448]
  elemento.srcset = larguras.map(largura => base + '-' + largura + '.webp ' + largura + 'w').join(', ')
  elemento.src = base + '-960.webp'
  return elemento
}

function cartao(produto, tipo, tamanhos) {
  const card = criar('article', tipo + (disponivel(produto) ? '' : ' esgotado'))
  const moldura = criar('div', 'moldura')
  moldura.append(imagem(produto, tamanhos))
  if (produto.precos.some(p => p.promocao)) moldura.append(criar('span', 'selo', 'Promoção'))
  const texto = criar('div', 'card-texto')
  const botao = criar('button', 'ver', 'Ver detalhes')
  botao.type = 'button'
  botao.setAttribute('aria-label', 'Ver detalhes de ' + produto.nome)
  botao.onclick = () => abrirProduto(produto.id)
  const pe = criar('div', 'card-pe')
  pe.append(preco(produto), botao)
  texto.append(criar('h3', '', produto.nome), criar('p', 'resumo', resumo(produto)), pe)
  card.append(moldura, texto)
  return card
}

/* Destaques, categorias e grade */

function desenharDestaques() {
  const escolhidos = destaques
    .map(nome => produtos.find(p => simplificar(p.nome) === nome))
    .filter(produto => produto && disponivel(produto))
  $('#listaDestaques').replaceChildren(...escolhidos.map(p =>
    cartao(p, 'destaque', '(max-width: 760px) 122vw, 640px')))
  $('#listaDestaques').setAttribute('aria-busy', 'false')
  $('#destaques').hidden = $('#linkDestaques').hidden = !escolhidos.length
}

function desenharCategorias() {
  // A API já devolve os produtos na ordem das categorias.
  const categorias = [...new Map(produtos.map(p => [p.categoria.id, p.categoria])).values()]
  if (!categorias.some(c => c.id === categoriaEscolhida)) categoriaEscolhida = null
  const opcoes = categorias.length ? [{id: null, nome: 'Todos'}, ...categorias] : []
  $('#categorias').replaceChildren(...opcoes.map(categoria => {
    const botao = criar('button', '', categoria.nome)
    botao.type = 'button'
    botao.setAttribute('aria-pressed', categoria.id === categoriaEscolhida)
    botao.onclick = () => {
      categoriaEscolhida = categoria.id
      for (const outro of $('#categorias').children) outro.setAttribute('aria-pressed', outro === botao)
      desenharGrade()
    }
    return botao
  }))
}

function desenharGrade() {
  const termo = simplificar($('#busca').value)
  const encontrados = produtos.filter(p =>
    (categoriaEscolhida === null || p.categoria.id === categoriaEscolhida) &&
    simplificar(p.nome).includes(termo))

  $('#grade').replaceChildren(...encontrados.map(produto => {
    const item = criar('li')
    item.append(cartao(produto, 'card', '(max-width: 760px) 270px, 380px'))
    return item
  }))
  $('#grade').setAttribute('aria-busy', 'false')
  $('#contagem').textContent = encontrados.length === 1 ? '1 sabor' : encontrados.length + ' sabores'

  if (encontrados.length) $('#recado').hidden = true
  else if (!produtos.length) {
    mostrarRecado('O cardápio está vazio agora', 'Volte em alguns minutos para conferir.', 'Atualizar', carregar)
  } else {
    mostrarRecado('Nenhum sabor encontrado', 'Confira a escrita ou veja o cardápio completo.', 'Ver todos os sabores', () => {
      $('#busca').value = ''
      categoriaEscolhida = null
      desenharCategorias()
      desenharGrade()
      $('#busca').focus()
    })
  }
}

function mostrarRecado(titulo, texto, acao, aoClicar) {
  $('#recadoTitulo').textContent = titulo
  $('#recadoTexto').textContent = texto
  $('#recadoBotao').textContent = acao
  $('#recadoBotao').onclick = aoClicar
  $('#recado').hidden = false
}

/* Detalhes. O endereço ganha #pizza-1: dá para compartilhar, e o botão Voltar fecha. */

const idNoEndereco = () => Number(location.hash.match(/^#pizza-(\d+)$/)?.[1]) || null

function abrirProduto(id) {
  history.pushState({detalhes: true}, '', '#pizza-' + id)
  mostrarDetalhes()
}

function mostrarDetalhes() {
  const id = idNoEndereco()
  const janela = $('#detalhes')
  if (!id) {
    if (janela.open) janela.close()
    return
  }
  const produto = produtos.find(p => p.id === id)
  janela.classList.toggle('esgotado', !!produto && !disponivel(produto))
  if (produto) {
    $('#detalhesFoto').replaceChildren(imagem(produto, '(max-width: 760px) max(100vw, 51vh), 910px'))
    $('#detalhesCategoria').textContent = produto.categoria.nome
    $('#detalhesNome').textContent = produto.nome
    $('#detalhesDescricao').textContent = produto.descricao ?? ''
    $('#detalhesPrecos').replaceChildren(...(disponivel(produto) ? produto.precos.map(p => {
      const linha = criar('li')
      const nome = criar('span', '', p.tamanho)
      nome.append(criar('small', '', fatias(p.fatias)))
      if (p.promocao) nome.append(criar('small', 'promocao', p.promocao))
      const valor = criar('strong')
      valor.append(...valores(p))
      linha.append(nome, valor)
      return linha
    }) : [criar('li', 'indisponivel', 'Indisponível no momento')]))
    $('#detalhesIngredientes').textContent = produto.ingredientes.length
      ? produto.ingredientes.join(', ') + '.'
      : 'Consulte nossa equipe sobre os ingredientes.'
  } else {
    // Link antigo, ou produto retirado do cardápio.
    if (janela.open) janela.close()
    else limparEndereco()
    $('#contagem').textContent = 'Esta pizza não está mais no cardápio. Veja as opções abaixo.'
    $('#cardapio').scrollIntoView()
    return
  }
  if (!janela.open) {
    janela.showModal()
    janela.scrollTop = 0
  }
}

// Chamada uma vez a cada fechamento, seja pelo X, pela tecla Esc ou pelo fundo.
function limparEndereco() {
  if (!idNoEndereco()) return
  // Aberto por um clique nesta página: volta. Aberto por um link: só limpa o endereço.
  if (history.state?.detalhes) history.back()
  else history.replaceState(null, '', location.pathname)
}

/* Carregamento */

async function carregar() {
  const primeira = !produtos.length
  if (primeira) {
    $('#recado').hidden = true
    $('#contagem').textContent = 'Carregando o cardápio…'
    $('#grade').hidden = false
  }
  try {
    const resposta = await fetch('/api/produtos?incluirIndisponiveis=true', {
      credentials: 'omit',   // A página é pública e não usa a sessão da equipe.
      signal: AbortSignal.timeout(15000)
    })
    if (!resposta.ok) throw new Error(resposta.status)
    const novos = await resposta.json()
    carregadoEm = Date.now()
    if (!primeira && JSON.stringify(novos) === JSON.stringify(produtos)) return
    produtos = novos
  } catch {
    if (!primeira) return   // Mantém o que já está na tela.
    $('#destaques').hidden = $('#linkDestaques').hidden = true
    $('#grade').hidden = true
    $('#contagem').textContent = ''
    mostrarRecado('Não conseguimos carregar o cardápio', 'Verifique sua conexão e tente de novo.', 'Tentar de novo', carregar)
    return
  }
  $('#grade').hidden = false
  desenharDestaques()
  desenharCategorias()
  desenharGrade()
  mostrarDetalhes()
}

$('#busca').oninput = desenharGrade
$('#formBusca').onsubmit = evento => {
  evento.preventDefault()
  $('#busca').blur()   // Esconde o teclado do celular.
}
$('#fecharDetalhes').onclick = () => $('#detalhes').close()
$('#detalhes').onclick = evento => { if (evento.target === $('#detalhes')) $('#detalhes').close() }
$('#detalhes').onclose = limparEndereco
addEventListener('popstate', () => { if (produtos.length) mostrarDetalhes() })

// Uma promoção pode começar ou terminar com a página aberta. Só redesenha se algo mudou.
setInterval(() => { if (!document.hidden && produtos.length) carregar() }, 60000)

// Quem volta à aba depois de um minuto vê preços e disponibilidade atuais.
document.addEventListener('visibilitychange', () => {
  if (!document.hidden && Date.now() - carregadoEm > 60000) carregar()
})

// O cabeçalho fica sólido quando o banner sai da tela.
new IntersectionObserver(([banner]) => $('#topo').classList.toggle('solido', !banner.isIntersecting),
  {rootMargin: '-80px 0px 0px'}).observe($('.banner'))

carregar()
