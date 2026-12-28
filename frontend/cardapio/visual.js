// Escolhas visuais do cardápio. Nomes, preços e disponibilidade sempre vêm da API.

// Fotos por produto. A chave é o nome em minúsculas e sem acentos.
// Para incluir uma: salve em img/ um arquivo de 1000 × 750 e outro de 480 × 360, com o final
// "-480", e acrescente uma linha aqui. Use só fotos do próprio produto ou com licença livre.
const fotos = {
  'marguerita': {arquivo: 'marguerita', descricao: 'Pizza marguerita inteira, vista de cima.'},
  'quatro queijos': {arquivo: 'quatro-queijos', descricao: 'Pizza de quatro queijos inteira, vista de cima.'}
}

// Produtos da seção Destaques, na ordem. Os que não estiverem disponíveis são ignorados.
const destaques = ['marguerita', 'quatro queijos']
