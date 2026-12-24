| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 5. Áudio

Não há arquivos de áudio. Ao iniciar, o jogo calcula cada amostra e entrega os buffers ao MonoGame. Leva um
instante, economiza megabytes e evita qualquer dúvida de licença.

## Um som em uma linha

Um efeito é uma varredura de uma frequência a outra, com forma de onda, duração e volume:

```csharp
Add(SoundCue.Jump, ToneGenerator.Generate(380f, 620f, 0.09f, Waveform.Triangle, 0.28f));
```

| Forma | Soa como | Usada em |
|---|---|---|
| Triangular | Uma flauta suave | Pulos, manobras, menus |
| Quadrada | Um fliperama antigo | Tropeços, avisos |
| Ruído | Ar e impactos | Vapor, pedras, rachaduras, trovão, queimaduras |

O ouvido lê a direção da varredura. Subir é bom ou para cima: pulo, manobra, estação pronta. Descer é ruim ou para
baixo: tropeço, queda, derrota.

O ruído aqui mantém um valor aleatório por um ciclo. A frequência define com que rapidez o valor muda: a 9000 Hz ele
chia como vapor, e a 220 Hz ronca como um tremor. O mesmo código, um número diferente.

## O envelope

Cada som tem um ataque de 4 ms e um decaimento linear. Sem o ataque, a onda saltaria do zero para um valor alto, e um
alto-falante reproduz esse salto como um estalo.

## A música

`MenuTheme` é um loop original de 16 compassos, uma "marcha a vapor" a 116 batidas por minuto:

- Dó - Lá menor - Fá - Sol, uma progressão que todo mundo já ouviu;
- uma melodia que usa só Dó, Ré, Mi, Sol e Lá (a escala pentatônica), em que nenhuma nota briga com outra;
- um baixo que alterna fundamental, quinta e oitava, como botas marchando;
- uma seção central sem o tambor, para o ouvido descansar.

Ela é dado, uma lista de notas com início e duração, e `SongRenderer` a transforma em amostras. Um filtro passa-baixa
suave tira a aspereza.

Música de menu é ouvida centenas de vezes, então os testes protegem o conforto de quem ouve: nada acima de Sol 5, só notas
da escala na melodia, toda nota dentro do loop e um volume seguro.

Durante uma prova não há música, o que deixa espaço para o próprio lugar.

## O som de um lugar

Vento, cachoeiras e tráfego distante são a mesma coisa: ruído por um filtro passa-baixa. Um filtro quase fechado dá uma cidade
grave; um aberto dá água correndo. Mover o filtro devagar dá rajadas. `AmbienceSynth` gera um loop de 8 s por cenário.

Um loop de ruído estala onde o fim encontra o começo, porque os dois não têm nada em comum. A solução é gerar um segundo a mais e
misturá-lo sobre o primeiro. As rajadas usam números inteiros de ciclos por loop, então também se encontram.

O som cresce com a altura e com o perigo, e sempre fica abaixo dos efeitos, porque um aviso precisa ser ouvido na tempestade.
Quando os braços cansam, um coração bate a 75 Hz, cada vez mais rápido: o jogador sente o fôlego sem olhar a barra.

## Volumes

São três: geral, música e efeitos. Os padrões são 80, 60 e 80. Se o computador não tiver dispositivo de áudio, o serviço
fica em silêncio e o jogo continua.
