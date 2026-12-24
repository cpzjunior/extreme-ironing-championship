| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 4. Projeto do campeonato

## Cinco notas, uma decisão cada

| Nota | Máximo | A pergunta que ela faz |
|---|---|---|
| Qualidade | 40 | Mais uma passada vale o tempo? |
| Dificuldade | 20 | Paro neste local ou sigo? |
| Estilo | 15 | Cabe uma manobra neste pulo? |
| Criatividade | 15 | Qual técnica ainda não mostrei? |
| Tempo | 10 | Já está bom o bastante? |

![As cinco notas, o total e a classificação de uma prova](../media/images/result.png)

Uma nota que não faz pergunta é só contabilidade. A qualidade vale mais porque, no fim, o esporte é passar
roupa.

## Risco e recompensa

Os locais ficam a 50%, 75% e 100% do percurso:

| Local | Dificuldade | Balanço | Solavancos |
|---|---|---|---|
| Seguro | 8 | x 0,7 | 25% mais raros |
| Arriscado | 14 | x 1 | normais |
| Insano | 20 | x 1,35 | 20% mais frequentes |

Seguir em frente é uma aposta: mais pontos, mas um percurso mais difícil, uma tábua mais instável e menos
tempo. A escolha é feita no meio da ação, com o relógio correndo, e não em um menu.

Dificuldade e tempo só contam por inteiro depois que metade da roupa está lisa. Sem isso, correr até o topo,
montar a tábua e sair na hora renderia 30 pontos por nada.

## Variedade vence repetição

Cada repetição de uma manobra ou pose vale metade da anterior: 2,5, 1,25, 0,62... A soma nunca passa do dobro
do primeiro valor. Repetir uma manobra cinquenta vezes dá no máximo 5 pontos, então encher os 15 pontos de
estilo exige variedade. A criatividade conta só técnicas diferentes: são seis, com 2,5 pontos cada.

| Comando | No ar | Na tábua, com o ferro encostado |
|---|---|---|
| X | Giro da tábua | Braço ao céu |
| Cima + X | Mortal | Flamingo |
| Baixo + X | Surfe na tábua | Reverência |

A primeira versão mostrava a criatividade como um número, e um jogador perguntou como ela funcionava. Um número diz
quanto, mas não o que fazer em seguida. Agora seis ícones acendem um a um, e uma linha mostra o comando do primeiro que
falta. Quando uma regra precisa de explicação fora do jogo, a tela é o lugar de consertar isso.

## A temporada

As colocações dão 10, 8, 6, 5, 4, 3, 2 e 1 pontos. A soma das cinco provas decide o título.

![A tela da temporada: provas à esquerda, classificação geral à direita](../media/images/championship.png)

| Prova | Colocação exigida | O que há de novo |
|---|---|---|
| Floresta | 6 | O básico; sem plataformas móveis nem pedras |
| Água | 6 | Balsas à deriva, plataformas frágeis, mais solavancos |
| Rocha | 5 | Fôlego limitado, pedras, vincos teimosos |
| Urbana | 5 | Elevadores, vento, seda que queima |
| Freestyle | qualquer | A sua própria mistura de tudo |

Não alcançar a colocação repete a prova com outro percurso e novas notas dos rivais. A exigência para
**avançar** é baixa e a exigência para **vencer** é alta: um iniciante vê o jogo todo, e um veterano ainda tem
um objetivo.

No Freestyle, o último local sozinho vale 12 pontos. O lugar, a roupa e a regra especial completam até o máximo
de 20: uma camiseta na floresta é fácil e vale pouco; um smoking na montanha, no caos, não é uma coisa nem outra.

![Freestyle: cada escolha mostra os pontos de dificuldade que acrescenta](../media/images/freestyle-setup.png)

## Rivais que não jogam

Simular sete rivais para uma tela de resultado seria lento, e ninguém veria. As notas deles vêm de uma tabela: a
média da CPU em cinco níveis de habilidade, mais uma modalidade favorita e dias bons e ruins. Um rival
consistente (Sir Crispin) varia cerca de 4 pontos; um imprevisível (Vinnie), cerca de 8.

Uma tabela pode envelhecer quando as regras mudam. `BalanceTests` joga as provas de novo e falha se a tabela
estiver a mais de 6 pontos da realidade.

## Equilíbrio por simulação

`CpuController` joga com os mesmos comandos de uma pessoa e comete erros humanos: pula do lugar errado, começa
manobras tarde demais, esquece o ferro. Um número, a habilidade, controla todos eles. Médias de 60 provas por
linha:

| Habilidade | Floresta | Água | Rocha | Urbana | Freestyle |
|---|---|---|---|---|---|
| 0,00 | 42 | 43 | 41 | 36 | 38 |
| 0,25 | 54 | 56 | 52 | 54 | 54 |
| 0,50 | 76 | 78 | 75 | 75 | 74 |
| 0,75 | 93 | 92 | 91 | 90 | 88 |
| 1,00 | 98 | 98 | 98 | 97 | 95 |

A CPU de cada habilidade também escolhe o local: Seguro abaixo de 0,35, Arriscado abaixo de 0,7 e Insano acima.
A coluna Freestyle usa a montanha, o vestido de seda e a ventania.

Outra simulação procurou percursos impossíveis: 12.600 provas com cada lugar, regra especial e três habilidades,
sempre mirando o último local. A primeira rodada deixou 27% delas sem terminar, e os motivos eram problemas reais
do jogo:

- as pedras caíam com tanta frequência que paredes altas não podiam ser escaladas;
- em uma balsa flutuante, o atleta ficava logo abaixo do fim da escada e soltava na hora.

Depois das correções, todas as 12.600 terminaram. Elas foram jogadas de novo quando chegaram as plataformas frágeis:
todas terminaram, e nenhuma média mudou mais de 2 pontos. A CPU não se cansa de falhar, então encontra o que um teste de
dez minutos deixa passar.

O que a simulação não diz é se o jogo é divertido, nem como uma pessoa se compara a uma habilidade de 0,5. Só
jogando para saber.

## Modo de depuração

Em builds Debug, F9 e F10 encerram uma prova pelo caminho normal, então dá para ver a temporada toda em um minuto.
F8 deixa a CPU jogar na sua frente, que é o jeito mais rápido de ver o que ela faz de errado. Veja as
[teclas de depuração](../03-how-to/README.pt-BR.md#teclas-de-depuração).
