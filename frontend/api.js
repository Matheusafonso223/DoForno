// Comunicação com a API do DoForno. Nenhuma outra parte do painel usa fetch.

// status 0: não houve resposta, então não dá para saber se a API processou o envio.
class ErroApi extends Error {
  constructor(mensagem, status) {
    super(mensagem)
    this.status = status
  }

  get semConfirmacao() {
    return this.status === 0 || this.status >= 500
  }
}

async function requisitar(metodo, caminho, corpo, cabecalhos = {}) {
  let resposta, dados
  try {
    resposta = await fetch('/api/' + caminho, {
      method: metodo,
      headers: corpo ? {'Content-Type': 'application/json', ...cabecalhos} : cabecalhos,
      body: corpo ? JSON.stringify(corpo) : undefined,
      cache: 'no-store',
      signal: AbortSignal.timeout(15000)
    })
    dados = await resposta.json()
  } catch {
    throw new ErroApi('Sem conexão com a API.', 0)
  }
  if (!resposta.ok) {
    // Erros de validação trazem uma lista por campo; os demais, só o título.
    const mensagem = Object.values(dados.errors ?? {}).flat()[0] ?? dados.title
    throw new ErroApi(mensagem ?? 'Erro inesperado.', resposta.status)
  }
  return dados
}

const api = {
  painel: () => requisitar('GET', 'painel'),
  produtos: () => requisitar('GET', 'produtos'),
  criarPedido: (pedido, chave) =>
    requisitar('POST', 'pedidos', pedido, {'Idempotency-Key': chave}),
  mudarStatus: (id, statusAtual, novoStatus) =>
    requisitar('PATCH', 'pedidos/' + id + '/status', {statusAtual, novoStatus}),
  cancelar: (id, statusAtual) =>
    requisitar('POST', 'pedidos/' + id + '/cancelamento', {statusAtual})
}
