// Dicas da tela de loading: uma aleatória a cada vez.
export const LOADING_TIPS: readonly string[] = [
  'Dica: no Fix o bug está sempre no código dado.',
  'Dica: no Style, compare sua tela com a referência antes de entregar.',
  'Dica: a ofensiva conta um dia com qualquer quest resolvida.',
  'Dica: a Biblioteca marca o item sozinha quando você abre o link.',
  'Dica: pets tristes voltam a sorrir no Veterinário.',
  'Dica: na Taberna, escolha a mesa do assunto para conversar.',
  'Dica: o rating só aparece a partir da liga Safira.',
  'Dica: Esc fecha a tela de cima e devolve você ao mapa.',
  'Dica: resolver a quest de novo não dá ouro, mas mostra as soluções.',
  'Dica: segure Shift para correr pelo mapa.'
];

export function randomTip(random: () => number = Math.random): string {
  return LOADING_TIPS[Math.floor(random() * LOADING_TIPS.length) % LOADING_TIPS.length];
}
