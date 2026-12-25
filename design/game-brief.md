# Resumo do jogo

- **Problema:** oferecer uma partida curta de esconde-esconde, com visual realista, que abre por um link.
- **Usuário:** quem está no computador e tem cinco minutos.
- **Objetivo do jogador:** escondido, chegar ao fim do tempo; procurando, achar os cinco.
- **Escopo do MVP:** uma casa com sete ambientes, seis personagens, dois papéis, três dificuldades.
- **Fora do escopo:** jogo online entre pessoas (o GitHub Pages só serve arquivos, seria preciso um servidor), celular e tablet.

## Regras
| Regra | Valor |
| :-- | :-- |
| Escondidos / procurador | 5 / 1 |
| Contagem | 10 s |
| Tempo limite | 120 s |
| Derrota do escondido | ser encontrado (suspeita chega a 100%) |
| Vitória do escondido | não ser encontrado até o fim |
| Vitória do procurador | encontrar os cinco |

## Critérios de aceite
- Dado que a contagem começou, quando passam 10 s, então a procura começa.
- Dado um escondido encontrado, quando a partida termina, então ele não vence.
- Na dificuldade Normal, entre 0,8 e 3,6 escondidos escapam em média, em 60 partidas simuladas.
- Fácil deixa escapar mais gente que Normal, e Normal mais que Difícil.

## Métricas para validar com jogadores
Partidas terminadas por sessão, taxa de vitória por papel e tempo de carregamento. Ainda sem coleta: se for ligada, avisar o jogador e tratar os dados conforme a LGPD.

## Riscos
Peso do download, desempenho em computadores sem placa de vídeo e repetição com um único mapa.
