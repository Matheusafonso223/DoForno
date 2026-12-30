// Funções usadas por todas as páginas do painel.
const $ = seletor => document.querySelector(seletor)

function criar(tag, texto = '') {
  const elemento = document.createElement(tag)
  elemento.textContent = texto
  return elemento
}

function dinheiro(valor) {
  return valor.toLocaleString('pt-BR', {style: 'currency', currency: 'BRL'})
}

// "R$ 40,00" riscado e "R$ 30,00". Sem promoção, só o preço.
function precoComDesconto(valor, original) {
  const elemento = criar('span')
  if (original) {
    const antigo = criar('s', dinheiro(original))
    antigo.setAttribute('aria-label', 'de ' + dinheiro(original))
    elemento.append(antigo, ' ')
  }
  elemento.append(criar('b', dinheiro(valor)))
  return elemento
}

function avisar(texto, tipo = 'sucesso') {
  const aviso = criar('p', texto)
  aviso.className = 'aviso ' + tipo
  $('#avisos').append(aviso)
  if ($('#avisos').children.length > 3) $('#avisos').firstChild.remove()
  setTimeout(() => aviso.remove(), tipo === 'sucesso' ? 4000 : 8000)
}
