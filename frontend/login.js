const formulario = document.querySelector('#formLogin')
const senha = document.querySelector('#senha')
const botao = document.querySelector('#entrar')
const erroLogin = document.querySelector('#erroLogin')

function mostrarErro(texto = '') {
  erroLogin.textContent = texto
  erroLogin.hidden = !texto
}

formulario.onsubmit = async evento => {
  evento.preventDefault()
  if (botao.disabled) return
  botao.disabled = true
  botao.textContent = 'Entrando…'
  mostrarErro()
  try {
    await api.entrar(formulario.email.value.trim(), senha.value)
    location.replace('/')
    return
  } catch (erro) {
    mostrarErro(erro.status === 429 ? 'Muitas tentativas. Aguarde um minuto e tente de novo.' : erro.message)
    senha.value = ''
    senha.focus()
  }
  botao.disabled = false
  botao.textContent = 'Entrar'
}

document.querySelector('#mostrar').onchange = evento => {
  senha.type = evento.target.checked ? 'text' : 'password'
}

// Quem já tem sessão vai direto para o painel.
api.sessao()
  .then(sessao => { if (sessao.autenticado) location.replace('/') })
  .catch(erro => mostrarErro(erro.message))
