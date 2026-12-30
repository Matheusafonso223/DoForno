// Comunicação com a API do DoForno. Nenhuma outra parte do painel usa fetch.

// status 0: não houve resposta, então não dá para saber se a API processou o envio.
class ErroApi extends Error {
  constructor(mensagem, status) {
    super(mensagem)
    this.status = status
  }

  // Com a sessão vencida (401), o envio também é guardado para repetir depois do login.
  get semConfirmacao() {
    return this.status === 0 || this.status === 401 || this.status >= 500
  }
}

// Prova para a API que o envio partiu desta página, e não de outro site.
let tokenCsrf = null

async function carregarSessao() {
  const sessao = await requisitar('GET', 'auth/sessao')
  tokenCsrf = sessao.tokenCsrf
  return sessao
}

async function requisitar(metodo, caminho, corpo, cabecalhos = {}, repetir = true) {
  if (metodo !== 'GET') {
    if (!tokenCsrf) await carregarSessao()
    cabecalhos = {...cabecalhos, 'X-CSRF-TOKEN': tokenCsrf}
  }
  let resposta, dados
  try {
    resposta = await fetch('/api/' + caminho, {
      method: metodo,
      headers: corpo ? {'Content-Type': 'application/json', ...cabecalhos} : cabecalhos,
      body: corpo ? JSON.stringify(corpo) : undefined,
      cache: 'no-store',
      signal: AbortSignal.timeout(15000)
    })
    dados = resposta.status === 204 ? null : await resposta.json()
  } catch {
    throw new ErroApi('Sem conexão com a API.', 0)
  }
  if (!resposta.ok) {
    // Token vencido: a API recusou sem processar, então é seguro buscar outro e repetir.
    if (dados.codigo === 'csrf' && repetir) {
      await carregarSessao()
      return requisitar(metodo, caminho, corpo, cabecalhos, false)
    }
    // Sessão encerrada: volta para a tela de login.
    if (resposta.status === 401 && caminho !== 'auth/login') location.replace('/login.html')
    // Erros de validação trazem uma lista por campo; os demais, só o título.
    const mensagem = Object.values(dados.errors ?? {}).flat()[0] ?? dados.title
    throw new ErroApi(mensagem ?? 'Erro inesperado.', resposta.status)
  }
  return dados
}

const api = {
  sessao: carregarSessao,
  entrar: (email, senha) => requisitar('POST', 'auth/login', {email, senha}),
  sair: () => requisitar('POST', 'auth/logout'),
  painel: () => requisitar('GET', 'painel'),
  produtos: () => requisitar('GET', 'produtos'),
  produtosComIndisponiveis: () => requisitar('GET', 'produtos?incluirIndisponiveis=true'),
  promocoes: () => requisitar('GET', 'promocoes'),
  criarPromocao: dados => requisitar('POST', 'promocoes', dados),
  editarPromocao: (id, dados) => requisitar('PUT', 'promocoes/' + id, dados),
  ativarPromocao: (id, ativa) => requisitar('PATCH', 'promocoes/' + id + '/ativa', {ativa}),
  criarPedido: (pedido, chave) =>
    requisitar('POST', 'pedidos', pedido, {'Idempotency-Key': chave}),
  mudarStatus: (id, statusAtual, novoStatus) =>
    requisitar('PATCH', 'pedidos/' + id + '/status', {statusAtual, novoStatus}),
  cancelar: (id, statusAtual) =>
    requisitar('POST', 'pedidos/' + id + '/cancelamento', {statusAtual})
}
