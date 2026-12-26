| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Arquitetura

## A regra principal

O `Core/` contém o jogo e não sabe que o MonoGame existe. Todo o resto pode depender do Core; o Core
só depende do .NET.

```
Scenes  UI  Rendering  Input  Audio  Localization  Settings
   \     \      |        |      |         |          /
    `-----`-----+--------+------+---------+---------'
                         v
                       Core          regras, física, CPU, campeonato, eventos
```

É a mesma ideia de manter as regras de negócio fora do framework web. O benefício aparece logo: um
teste joga uma prova inteira em poucos milissegundos, sem janela, e os testes de equilíbrio jogam
centenas delas a cada execução.

## Uma prova, do botão ao som

1. `PerformanceScene.Update` pede um `AthleteCommand` a um `IAthleteController`.
2. `Performance.Step(command, dt)` aplica as regras e move tudo.
3. Quando algo acontece, ela publica um evento, como `TrickLanded`.
4. A cena, inscrita em `Enter`, toca um som e mostra uma mensagem.

```csharp
On<TrickLanded>(trick => Announce(SoundCue.Trick,
    $"{Text.Get($"trick.{trick.Kind}")} {Points(trick.Points)}", AboveAthlete(trick.Position), good: true));
```

`Performance` não sabe que sons existem. As inscrições são descartadas em `Exit`; sem isso, uma cena
encerrada continuaria reagindo.

## Um comando para todos

O teclado, o mouse, o gamepad, os dedos e a CPU devolvem o mesmo registro pequeno:

```csharp
public readonly record struct AthleteCommand(
    Vector2 Move, bool JumpPressed, bool JumpHeld, bool TrickPressed,
    bool ActionPressed, bool ActionHeld, bool FinishPressed);
```

Um comando é uma intenção, nunca um resultado. O mouse diz "para lá", não "o ferro está lá", e por
isso obedece à mesma velocidade máxima das setas. O mesmo botão também significa coisas diferentes em
cada fase (pulo no percurso, vapor na tábua), e só as regras decidem qual.

## Diferenças são dados

As modalidades diferem em vento, fôlego, pedras, plataformas móveis e mais. Tudo isso vive no
registro `EventRules`:

```csharp
Scenery.Rocky => new EventRules
{
    Links = 18, GapFactor = 0.68f, ClimbChance = 0.42f, StaminaSeconds = 3.6f, RockPeriod = 4.2f, ...
},
```

Regras especiais são transformações com `with`, e elas se combinam. O Caos são só quatro delas em
sequência. A simulação nunca pergunta "é a Rocha?": ela só lê números. Uma variação nova é uma
entrada nova, não um desvio novo em cinco lugares.

## O acaso tem semente

O percurso, a roupa e os solavancos vêm de uma semente. A mesma semente com os mesmos comandos dá
sempre o mesmo resultado, o que torna os bugs repetíveis e os saves minúsculos: uma temporada é uma
semente e até cinco notas. Os resultados dos rivais são recalculados quando preciso.

`string.GetHashCode` e `System.HashCode` mudam a cada execução do programa, então
`ChampionshipProgress` mistura as próprias sementes. A decoração tem uma armadilha parecida: um
`Random` dentro de `Draw` daria uma imagem diferente a cada quadro, então `WorldArt.Hash` transforma
um índice em um número estável.

## Raiz de composição e cenas

`IroningGame.LoadContent` cria cada serviço uma vez e os entrega em `GameServices`. Não há contêiner
nem variáveis globais: com uma dúzia de objetos, ler as chamadas dos construtores é a documentação
mais simples.

`SceneManager` é uma máquina de estados com troca adiada. Uma cena pode pedir outra no meio do
próprio `Update`; a mudança acontece no início do quadro seguinte.

## Um jogo, várias plataformas

`Platforms/IGamePlatform.cs` lista tudo o que muda entre os sistemas: onde ficam os saves, se o
jogo pode fechar e quais controles existem. As cenas fazem perguntas
("posso sair?") e nunca verificam em que sistema estão.

| Projeto | Classe de plataforma | Saves | Fica de fora |
|---|---|---|---|
| `src/ExtremeIroningChampionship` | `DesktopPlatform` | Arquivos | — |
| `src/ExtremeIroningChampionship.Web` | `WebPlatform` | `localStorage` do navegador | Capturas, "Sair" |
| `src/ExtremeIroningChampionship.Android` | `AndroidPlatform` | Arquivos do aplicativo | Capturas, opções de janela |

Os projetos web e Android incluem os arquivos do projeto de desktop, em vez de referenciar uma
biblioteca, porque cada um compila com um pacote diferente do MonoGame.

O toque é mais um controle. `TouchAthlete` recebe dedos e devolve o mesmo `AthleteCommand` do teclado, e
por isso pode ser testado sem um celular: um dos testes joga provas inteiras só com dedos.
`TouchLayout` diz onde fica cada botão, tanto para o desenho quanto para a entrada. Três decisões importam:

- **Cada fase tem os seus botões**, porque cabem poucos em uma tela.
- **Um dedo fica com o controle em que encostou** e não vale na fase seguinte. Sem isso, o dedo que
  equilibrou a tábua queimaria a roupa.
- **O direcional tem oito direções**, como as setas. Os pulos são medidos para a velocidade máxima, e um
  direcional empurrado pela metade ficaria no meio do caminho.

## Tela virtual

Tudo é desenhado em 1280x720 em um render target e depois escalado com barras pretas. As cenas nunca
veem o tamanho da janela. As capturas leem esse alvo, então têm sempre o mesmo tamanho.

O mundo também é desenhado com uma **matriz** (`WorldCamera.Transform`). Em um local de passar roupa, a câmera se
aproxima e a imagem balança, mas nenhum código de desenho sabe disso: tudo é desenhado reto, e a matriz muda o
resultado. A roupa usa o mesmo truque. `IroningView` trabalha em unidades de tecido, e uma matriz a coloca na tela.
O mouse precisa da conversão inversa, que um teste compara com a primeira.

![A estação inclina enquanto uma onda passa; a roupa segue a própria matriz](../media/images/ironing-wave.png)

## Atmosfera sem lista de partículas

`Atmosphere` desenha chuva, neve, folhas, pássaros, tráfego e relâmpagos. Nada disso fica guardado. Cada gota calcula o
próprio lugar a partir do índice e do tempo, e dá a volta quando sai da tela:

```csharp
var y = Wrap(hash / 1400 % 860 + time * speed - origin.Y, 860f) - 70f;
```

Nada é criado, atualizado ou removido, e o movimento da câmera é só mais uma subtração. Tudo fica em `Rendering/` porque
não muda nenhuma regra: desligar nunca altera uma nota.

Dois limites protegem as pessoas. O relâmpago é um clarão único que se apaga, com pelo menos quatro segundos entre um e
outro, porque clarões rápidos podem fazer mal a pessoas com epilepsia fotossensível. E uma opção desliga clarões, tremor,
balanço e clima para quem enjoa com movimento.

## Saves

`JsonFileStore<T>` grava JSON legível na pasta de dados do aplicativo. A leitura sempre termina em
`Sanitize`, porque um arquivo pode ter sido editado, danificado ou vir de outra versão. Um arquivo
quebrado gera valores novos, nunca um travamento. Se a pasta de dados do aplicativo não existir ou não
aceitar gravação, `SaveFolder` tenta a pasta do usuário e depois uma temporária, e nesse último caso o
jogo mostra um aviso.
