| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# Extreme Ironing Championship: Flat Out Peril

Um jogo de esporte e aventura feito com MonoGame (C#/.NET). Corra, pule e escale até um lugar
absurdo com uma tábua nas costas, monte-a e passe uma roupa enquanto ondas, tremores e rajadas
fazem de tudo para estragar o serviço. Cinco juízes dão as notas, e sete rivais querem o seu título.

Este é um **jogo didático**, feito com a skill
[create-didactic-monogame](https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame):
o código é todo documentado, e a [documentação](#aprenda-com-o-código) explica como e por que ele
foi feito assim.

## Recursos

- **Três fases por prova:** um percurso atlético, o equilíbrio para montar a tábua e a passadoria.
- **Escolha o seu risco:** todo percurso tem três locais (Seguro, Arriscado e Insano). O mais
  distante vale mais, mas balança mais e custa tempo.
- **Manobras e poses:** três manobras no ar e três poses na tábua. Variar compensa: cada
  repetição vale metade, e seis ícones mostram quais técnicas ainda faltam.
- **Passadoria com consequências:** o tecido esquenta e queima, as cruzes azuis pedem vapor, e o
  ferro que não é levantado antes de um solavanco escorrega.
- **Sensação de perigo:** um abismo com altímetro, tempestade, neve e chuva, plataformas que racham
  e caem, uma tábua que balança, vento e batimentos cardíacos. Tudo que é visual pode ser acalmado
  nas opções.
- **Campeonato mundial:** Floresta, Água, Rocha, Urbana e a final Freestyle, em que você escolhe
  o lugar, a roupa e o risco. Alcance a colocação exigida para avançar; a soma dos pontos decide
  o título.
- **Prova rápida:** qualquer lugar, roupa, tamanho de percurso e regra especial (ventania, chuva
  de pedras, braços cansados, ferro turbo, baixa gravidade, caos), com um recorde por lugar.
- **Opções:** 5 idiomas (English, Português, Español, Italiano, Deutsch); volumes geral, da música
  e dos efeitos; teclado, teclado + mouse, gamepad ou toque; tela cheia; 4 temas de cores; chave para
  tremor, balanço, clarões e clima; e apagar o progresso.
- **Sem arquivos de arte ou som:** tudo é desenhado com formas e sintetizado em código.

## Capturas de tela

<table>
<tr>
<td align="center"><img src="docs/media/images/main-menu.png" alt="Menu principal"><br><sub>Menu principal</sub></td>
<td align="center"><img src="docs/media/images/forest-trick.png" alt="Floresta: a primeira manobra vale criatividade"><br><sub>Floresta: a primeira manobra vale criatividade</sub></td>
<td align="center"><img src="docs/media/images/water-fragile-platform.png" alt="Água: uma plataforma frágil cai atrás do atleta"><br><sub>Água: uma plataforma frágil cai atrás do atleta</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/rocky-falling-rock.png" alt="Rocha: uma pedra prestes a atingir o atleta"><br><sub>Rocha: uma pedra prestes a atingir o atleta</sub></td>
<td align="center"><img src="docs/media/images/urban-rooftops.png" alt="Urbana: telhados, chuva e vento"><br><sub>Urbana: telhados, chuva e vento</sub></td>
<td align="center"><img src="docs/media/images/ironing-wave.png" alt="Passadoria enquanto uma onda atinge a estação"><br><sub>Passadoria enquanto uma onda atinge a estação</sub></td>
</tr>
<tr>
<td align="center"><img src="docs/media/images/result.png" alt="As cinco notas e a classificação"><br><sub>As cinco notas e a classificação</sub></td>
<td align="center"><img src="docs/media/images/championship.png" alt="A temporada e a classificação geral"><br><sub>A temporada e a classificação geral</sub></td>
<td align="center"><img src="docs/media/images/freestyle-setup.png" alt="Montando a apresentação na final Freestyle"><br><sub>Montando a apresentação na final Freestyle</sub></td>
</tr>
</table>

## Vídeos

<table>
<tr>
<td align="center"><a href="docs/media/videos/video-20261224-203405.mp4"><img src="docs/media/images/video-forest.png" alt="Floresta: uma prova completa, do percurso aos juízes (1:15)"></a><br><sub>▶ Floresta: uma prova completa, do percurso aos juízes (1:15)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-203529.mp4"><img src="docs/media/images/video-water.png" alt="Água: o percurso na tempestade (0:34)"></a><br><sub>▶ Água: o percurso na tempestade (0:34)</sub></td>
<td align="center"><a href="docs/media/videos/video-20261224-203730.mp4"><img src="docs/media/images/video-rocky.png" alt="Rocha: a escalada entre pedras (1:01)"></a><br><sub>▶ Rocha: a escalada entre pedras (1:01)</sub></td>
</tr>
</table>

Clique em uma imagem para abrir o vídeo. Os vídeos não têm som; foram gravados com F3 em um build Debug.

## Requisitos

O jogo de desktop só precisa do [.NET 10 SDK](https://dotnet.microsoft.com/download). As outras
versões são opcionais:

| Versão | Projeto | MonoGame | O que instalar além do .NET |
|---|---|---|---|
| Desktop (Windows, Linux, macOS) | `src/ExtremeIroningChampionship` | DesktopGL 3.8.6.1 | Nada |
| Navegador | `src/ExtremeIroningChampionship.Web` | WebGL2 3.8.7-preview.1 (uma prévia) | Workload `wasm-tools` |
| Android 9 ou mais novo | `src/ExtremeIroningChampionship.Android` | Android 3.8.6.1 | Workload `android`, Android SDK e um JDK |

Os comandos estão em [Gerar as versões de navegador e Android](docs/03-how-to/README.pt-BR.md#gerar-as-versões-de-navegador-e-android).

## Executar

```bash
dotnet run --project src/ExtremeIroningChampionship
dotnet test
```

O primeiro build restaura as ferramentas de conteúdo do MonoGame (`.config/dotnet-tools.json`) e
compila as fontes.

## Como jogar

| | Teclado | Teclado + mouse | Gamepad | Toque |
|---|---|---|---|---|
| Mover e escalar | Setas ou WASD | Setas ou WASD | Analógico esquerdo ou direcional | Polegar esquerdo, em qualquer ponto da metade esquerda |
| Pular (segure para subir mais) | Espaço | Espaço | A | Botão grande à direita |
| Manobra no ar (+ cima ou baixo para outras) | X ou K | X ou K | X | Botão menor ao lado |
| Montar a estação | E ou J | E ou J | B | Botão que aparece na estação |
| Nivelar a tábua | Esquerda e direita | Esquerda e direita | Analógico esquerdo | Segure a metade esquerda ou a direita |
| Mover o ferro | Setas ou WASD | Mouse | Analógico esquerdo | Arraste sobre a roupa |
| Encostar o ferro | Segure E ou J | Segure o botão esquerdo | Segure RT ou B | Mantenha o dedo na roupa |
| Vapor | Segure Espaço | Segure o botão direito | Segure LT ou A | Segure o botão grande à esquerda |
| Pose (+ cima ou baixo para outras) | X ou K | Botão do meio ou X | X | Um botão para cada pose |
| Entregar a roupa | Enter | Enter | Y | Botão no alto, à esquerda |
| Pausar | Esc | Esc | Start | Botão no canto superior direito |

No toque, o ferro fica um pouco acima do dedo, para a mão não esconder a roupa, e os menus têm um
direcional, um **OK** e um **X** (voltar) na tela. Os controles são escolhidos nas opções.

Tela cheia é F11 ou Alt+Enter. **F2** salva uma captura de tela e **F3** inicia e encerra um vídeo
(precisa do ffmpeg, veja [como fazer](docs/03-how-to/README.pt-BR.md#capturas-de-tela-e-vídeos)).

Dicas:

- Segure para cima perto de um tronco, escada, parede ou corda para se agarrar. Os braços cansam:
  olhe a barra verde.
- Comece a manobra no início do pulo. Pousar no meio dela é um tropeço.
- Bordas laranja são frágeis: você tem 1,2 s para sair. Elas voltam depois.
- Não pare o ferro. Quando a faixa vermelha aparecer, levante-o.
- Você decide quando está bom: entregue a roupa antes que o tempo coma os pontos.

Em builds Debug, **F8** liga o piloto automático, **F9** vence e **F10** perde a prova.

## Aprenda com o código

| Capítulo | O que você vai aprender |
|---|---|
| [1. Arquitetura](docs/01-architecture/README.pt-BR.md) | Camadas, a regra "o Core não conhece o MonoGame", eventos, regras como dados |
| [2. Laço do jogo e física](docs/02-physics/README.pt-BR.md) | Passo fixo, pulos tolerantes, pouso por varredura, funções do tempo, um pêndulo invertido, calor em uma grade |
| [3. Receitas](docs/03-how-to/README.pt-BR.md) | Adicionar lugar, roupa, regra, manobra, rival e idioma; captura e release |
| [4. Projeto do campeonato](docs/04-championship/README.pt-BR.md) | Notas, risco e recompensa, rivais sem simulação, equilíbrio por simulação |
| [5. Áudio](docs/05-audio/README.pt-BR.md) | Como sons e música são sintetizados sem arquivos |

Regras impostas pelo build: avisos são erros, sem usings implícitos, tipos de referência
anuláveis e **documentação XML obrigatória** para todo membro público.

## Release

`scripts/publish.ps1` roda os testes e gera um pacote independente por sistema em
`artifacts/release/<versão>/` ([detalhes](docs/03-how-to/README.pt-BR.md#publicar-uma-release)).

## Contribuição e licença

Contribuições são bem-vindas: veja [CONTRIBUTING](CONTRIBUTING.pt-BR.md). O código está sob a
[Licença MIT](LICENSE).

## Créditos

Conceito original: [Extreme Ironing Championship: Flat Out Peril](https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/extreme-ironing-championship-flat-out-peril),
do repositório [project-ideas](https://github.com/cpzjunior/project-ideas). É inspirado no esporte
real de passadoria extrema.

Fontes: [Archivo Black](https://github.com/Omnibus-Type/ArchivoBlack) e Anonymous Pro (Mark
Simonson), ambas sob a SIL Open Font License (veja `src/ExtremeIroningChampionship/Content/Fonts`).
Música e efeitos sonoros: originais, gerados pelo código do jogo. Todos os rivais são fictícios.
