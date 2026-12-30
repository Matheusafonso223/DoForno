// Escolhas visuais do cardápio. Nomes, preços e disponibilidade sempre vêm da API.

// Fotos por produto. A chave é o nome em minúsculas e sem acentos.
// Cada foto tem quatro larguras em img/pizzas/ (480, 720, 960 e 1448 pixels, na proporção 4:3),
// com o nome terminado em "-480.webp", "-720.webp" etc. O navegador baixa só a que precisa.
const fotos = {
  'calabresa': {
    arquivo: 'calabresa',
    descricao: 'Pizza de calabresa inteira, vista de cima, com rodelas de calabresa, cebola e orégano.'
  },
  'marguerita': {
    arquivo: 'marguerita',
    descricao: 'Pizza marguerita inteira, vista de cima, com rodelas de tomate e folhas de manjericão.'
  },
  'quatro queijos': {
    arquivo: 'quatro-queijos',
    descricao: 'Pizza de quatro queijos inteira, vista de cima, com queijo dourado e pedaços de gorgonzola.'
  },
  'frango com catupiry': {
    arquivo: 'frango-com-catupiry',
    descricao: 'Pizza de frango com catupiry inteira, vista de cima, com frango desfiado e catupiry em faixas cruzadas.'
  }
}

// Produtos da seção Destaques, na ordem. Os que não estiverem disponíveis são ignorados.
const destaques = ['marguerita', 'quatro queijos']
