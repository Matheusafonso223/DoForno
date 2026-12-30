// Janela de conversa do Xau. As respostas, os preços e as recomendações vêm da API.
// Usa criar, dinheiro, imagem e abrirProduto, de cardapio.js.
const xau = (() => {
  const CHAVE = 'doforno-xau'          // Conversa guardada só nesta aba.
  const MAXIMO_DE_MENSAGENS = 60
  const ESPERA_MINIMA = 600            // Tempo do "digitando", para a resposta não surgir de repente.
  const inicial = () => ({
    contexto: null,
    sugestoes: ['Ver cardápio', 'Me recomende uma pizza', 'Quero economizar', 'Ver promoções', 'Surpreenda-me'],
    mensagens: [{
      autor: 'xau',
      texto: 'Olá! Eu sou o Xau, assistente virtual do DoForno!\nTá na dúvida do que pedir? Deixa comigo! 🍕',
      pizzas: []
    }]
  })

  const area = $('#assistente')
  const botao = $('#xauAbrir')
  const janela = $('#xauJanela')
  const lista = $('#xauMensagens')
  const campo = $('#xauTexto')
  const enviarBotao = $('#xauEnviar')

  let conversa = ler()
  let enviando = false

  /* Histórico da sessão */

  function ler() {
    try {
      const salva = JSON.parse(sessionStorage.getItem(CHAVE))
      if (Array.isArray(salva?.mensagens) && salva.mensagens.length && Array.isArray(salva.sugestoes)) return salva
    } catch { /* Conversa ilegível ou armazenamento bloqueado: começa outra. */ }
    return inicial()
  }

  function guardar() {
    conversa.mensagens = conversa.mensagens.slice(-MAXIMO_DE_MENSAGENS)
    try { sessionStorage.setItem(CHAVE, JSON.stringify(conversa)) } catch { /* Segue sem guardar. */ }
  }

  /* Desenho */

  function cartaoDePizza(pizza) {
    const card = criar('article', 'xau-pizza')
    const texto = criar('div', 'xau-pizza-texto')
    const valor = criar('p', 'preco')
    if (pizza.temOutrosTamanhos) valor.append(criar('small', '', 'a partir de '))
    valor.append(dinheiro(pizza.preco))
    if (pizza.precoOriginal) {
      const antigo = criar('s', '', dinheiro(pizza.precoOriginal))
      antigo.setAttribute('aria-label', 'antes ' + dinheiro(pizza.precoOriginal))
      valor.append(' ', antigo)
    }
    const ver = criar('button', 'ver', 'Ver pizza')
    ver.type = 'button'
    ver.setAttribute('aria-label', 'Ver pizza ' + pizza.nome)
    ver.onclick = () => verPizza(pizza.id)
    const pe = criar('div', 'xau-pizza-pe')
    pe.append(valor, ver)
    texto.append(criar('h3', '', pizza.nome))
    if (pizza.promocao) texto.append(criar('p', 'xau-promocao', pizza.promocao))
    texto.append(criar('p', 'resumo', pizza.descricao ?? pizza.tamanho + ', ' + fatias(pizza.fatias)), pe)
    card.append(imagem(pizza, '240px'), texto)
    return card
  }

  function balao(mensagem) {
    const item = criar('div', 'xau-mensagem ' + mensagem.autor)
    item.append(criar('span', 'oculto', mensagem.autor === 'xau' ? 'Xau disse:' : 'Você disse:'))
    item.append(criar('p', 'xau-balao', mensagem.texto))
    if (mensagem.pizzas?.length) {
      const pizzas = criar('div', 'xau-pizzas')
      pizzas.append(...mensagem.pizzas.map(cartaoDePizza))
      item.append(pizzas)
    }
    return item
  }

  function desenharSugestoes() {
    $('#xauSugestoes').replaceChildren(...conversa.sugestoes.map(texto => {
      const sugestao = criar('button', texto === 'Reiniciar atendimento' ? 'discreta' : '', texto)
      sugestao.type = 'button'
      sugestao.onclick = () => enviar(texto)
      return sugestao
    }))
    $('#xauSugestoes').scrollLeft = 0
  }

  function desenharTudo() {
    lista.replaceChildren(...conversa.mensagens.map(balao))
    desenharSugestoes()
    rolar(false)
  }

  // Resposta mais alta que a janela: para no começo dela, e não no fim.
  function rolar(suave = true, item = lista.lastElementChild) {
    if (!item) return
    const fim = lista.scrollHeight - lista.clientHeight
    const comeco = item.offsetTop - lista.offsetTop - 12
    lista.scrollTo({top: Math.min(fim, comeco), behavior: suave && !matchMedia('(prefers-reduced-motion: reduce)').matches ? 'smooth' : 'instant'})
  }

  function acrescentar(mensagem) {
    conversa.mensagens.push(mensagem)
    lista.append(balao(mensagem))
    rolar()
  }

  /* Envio */

  async function pedir(mensagem) {
    const resposta = await fetch('/api/assistente/mensagem', {
      method: 'POST',
      credentials: 'omit',   // Conversa pública: não envia nenhuma sessão.
      headers: {'Content-Type': 'application/json'},
      body: JSON.stringify({mensagem, contexto: conversa.contexto}),
      signal: AbortSignal.timeout(15000)
    })
    if (resposta.ok) return resposta.json()
    const erro = new Error('HTTP ' + resposta.status)
    erro.status = resposta.status
    throw erro
  }

  async function enviar(texto, repetindo = false) {
    texto = texto.trim()
    if (!texto || enviando) return
    enviando = true
    enviarBotao.disabled = true
    $('#xauSugestoes').replaceChildren()
    lista.querySelector('.xau-erro')?.remove()
    if (!repetindo) acrescentar({autor: 'cliente', texto})

    const digitando = criar('div', 'xau-mensagem xau xau-digitando')
    digitando.append(criar('span', 'oculto', 'Xau está digitando'), criar('i'), criar('i'), criar('i'))
    lista.append(digitando)
    rolar()

    try {
      const [resposta] = await Promise.all([pedir(texto), new Promise(pronto => setTimeout(pronto, ESPERA_MINIMA))])
      digitando.remove()
      if (resposta.reiniciada) {
        conversa = inicial()
        desenharTudo()
      } else {
        conversa.contexto = resposta.contexto
        conversa.sugestoes = resposta.sugestoes
        acrescentar({autor: 'xau', texto: resposta.texto, pizzas: resposta.pizzas})
        desenharSugestoes()
      }
      guardar()
    } catch (erro) {
      digitando.remove()
      mostrarErro(texto, erro.status)
    } finally {
      enviando = false
      enviarBotao.disabled = false
      rolar()
    }
  }

  // O erro não entra no histórico: some quando a conversa continua.
  function mostrarErro(texto, status) {
    const item = criar('div', 'xau-mensagem xau xau-erro')
    item.append(criar('p', 'xau-balao', status === 429
      ? 'Recebi muitas mensagens seguidas. Espere um minuto e tente de novo.'
      : 'Não consegui responder agora. Verifique sua conexão e tente de novo.'))
    const tentar = criar('button', 'ver', 'Tentar de novo')
    tentar.type = 'button'
    tentar.onclick = () => {
      campo.focus({preventScroll: true})
      enviar(texto, true)
    }
    item.append(tentar)
    lista.append(item)
    desenharSugestoes()
  }

  /* Abrir e fechar */

  function abrir() {
    janela.hidden = false
    area.classList.add('aberto')
    botao.setAttribute('aria-expanded', 'true')
    ajustarAltura()
    rolar(false)
    // No celular, focar o campo abriria o teclado por cima da conversa.
    if (matchMedia('(hover: hover) and (min-width: 761px)').matches) campo.focus()
    else janela.focus()
  }

  function fechar() {
    janela.hidden = true
    area.classList.remove('aberto')
    botao.setAttribute('aria-expanded', 'false')
    botao.focus()
  }

  async function verPizza(id) {
    if (!produtos.length) await carregar()
    // Se o preço mudou ou a pizza saiu do cardápio, abrirProduto trata do aviso.
    if (!produtos.some(produto => produto.id === id)) fechar()
    abrirProduto(id)
  }

  // Com o teclado do celular aberto, a janela ocupa só a parte visível da tela.
  function ajustarAltura() {
    if (!window.visualViewport || janela.hidden) return
    area.style.setProperty('--xau-altura', visualViewport.height + 'px')
    area.style.setProperty('--xau-topo', visualViewport.offsetTop + 'px')
  }
  window.visualViewport?.addEventListener('resize', ajustarAltura)
  window.visualViewport?.addEventListener('scroll', ajustarAltura)

  botao.onclick = () => janela.hidden ? abrir() : fechar()
  $('#xauFechar').onclick = fechar
  janela.onkeydown = evento => {
    if (evento.key === 'Escape') fechar()
  }
  $('#xauForm').onsubmit = evento => {
    evento.preventDefault()   // Enter e o botão chegam aqui.
    if (enviando || !campo.value.trim()) return
    const texto = campo.value
    campo.value = ''
    enviar(texto)
  }

  desenharTudo()
  area.hidden = false
  return {abrir, fechar}
})()
