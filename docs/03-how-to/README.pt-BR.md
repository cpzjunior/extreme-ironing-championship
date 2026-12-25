| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. Receitas

Os caminhos são relativos a `src/ExtremeIroningChampionship/`.

## Adicionar uma roupa

1. Adicione um valor a `GarmentKind` em `Core/Catalogs.cs`.
2. Descreva-a em `GarmentTraits.Of` (`Core/Cloth.cs`): parte teimosa, velocidade de aquecimento e de
   alisamento.
3. Dê uma cor em `IroningView.GarmentColor` e, se quiser, detalhes em `DrawDetails`.
4. Defina o bônus dela no Freestyle em `RulesCatalog.GarmentBonus`.
5. Adicione `garment.<Nome>` e `garment.<Nome>.help` aos cinco arquivos de idioma.

Os menus listam o enum inteiro, então a roupa aparece sozinha.

## Adicionar uma regra especial

1. Adicione um valor a `EventModifier`.
2. Diga o que muda em `EventRules.Apply`:

```csharp
EventModifier.Gale => this with { Wind = Wind + 260f, Wobble = Wobble + 0.15f },
```

3. Adicione `modifier.<Nome>` e `modifier.<Nome>.help`.

Os testes de percurso rodam cada modificador em cada cenário, então já verificam se a sua regra deixa os
percursos possíveis.

## Adicionar um lugar

1. Adicione um valor a `Scenery` e as regras dele a `RulesCatalog.ForScenery`.
2. Adicione as cores a `SceneryPalette.Of`.
3. Desenhe-o em `WorldArt`: camada distante, suporte e plataforma. Dê a ele clima e solavanco em `Atmosphere`, um som em
   `AmbienceSynth.Render` e uma altitude em `PerformanceHud.DrawAltitude`.
4. Adicione `scenery.<Nome>` e `jolt.<Nome>` (o aviso dos solavancos).

Para uma prova nova do campeonato, adicione também um valor a `Discipline`, uma linha a
`RulesCatalog.For`, a colocação exigida em `ChampionshipProgress.PlaceNeeded`, as médias em
`RivalCatalog.ExpectedScore` e os textos `discipline.<Nome>` e `discipline.<Nome>.text`.

## Adicionar uma manobra

1. Adicione um valor a `TrickKind`.
2. Escolha o comando dela em `Performance.StepTrick`.
3. Anime-a em `AthleteArt.Draw`.
4. Adicione `trick.<Nome>` aos idiomas.

`StyleJudge.TechniquePoints` divide os 15 pontos de criatividade por seis técnicas: com uma sétima, mude o
divisor.

## Adicionar um rival

Adicione uma linha a `RivalCatalog.All`, em ordem de habilidade, e as falas `rival.<Id>.intro`, `.win` (o
rival ficou à frente) e `.lose`. `ChampionshipProgress.PointsByPlace` precisa de mais um número, porque há
mais uma colocação. Use só pessoas inventadas.

## Adicionar um texto ou um idioma

Um texto precisa da mesma chave em `en`, `pt-BR`, `es`, `it` e `de`. Os testes falham se faltar uma chave ou
um `{0}`, ou se um caractere não estiver nas fontes.

Para um idioma, crie `Content/Lang/<código>.json` e registre-o em `LanguageCatalog`. Caracteres fora do
Latin-1 também precisam de novas regiões nos arquivos `.spritefont`.

## Adicionar uma tela

Herde de `Scene`, monte um `Menu` no construtor e troque com `Services.Scenes.Switch(...)`. `MainMenuScene`
é o exemplo mais curto. Se ela se inscrever em eventos, faça isso em `Enter` e descarte em `Exit`.

## Simular o equilíbrio

`TestTools.SimulateMany` joga quantas provas você quiser:

```csharp
var results = TestTools.SimulateMany(RulesCatalog.For(Discipline.Urban), skill: 0.5f, count: 100);
var average = results.Average(r => r.Score.Total);
```

Depois de mudar a física, as regras ou a CPU, compare as médias com `RivalCatalog.ExpectedScore`. Um teste
falha quando a diferença passa de 6 pontos.

## Capturas de tela e vídeos

- **F2** salva um PNG de 1280x720 em `Imagens/Extreme Ironing Championship/`.
- **F3** inicia e encerra um MP4 em `Vídeos/Extreme Ironing Championship/`. Um ponto vermelho pisca durante
  a gravação; ele não aparece no vídeo.

Uma gravação fica assim (clique para abrir o vídeo):

[![Capa do vídeo da Floresta](../media/images/video-forest.png)](../media/videos/video-20261224-203405.mp4)

Vídeos precisam do ffmpeg no `PATH`. No Windows: `winget install Gyan.FFmpeg`; depois reabra o terminal e a
IDE, porque eles mantêm o `PATH` antigo. Encerre com F3 ou fechando a janela. Matar o processo com o botão
Stop do depurador pode deixar um arquivo quebrado.

Os vídeos são mudos: o MonoGame não expõe o áudio mixado. Para um trailer com som, use um programa como o OBS
Studio.

## Teclas de depuração

Builds Debug (o padrão do `dotnet run`) têm três teclas durante uma prova:

| Tecla | O que faz |
|---|---|
| F8 | Piloto automático: a CPU joga; aperte de novo para assumir |
| F9 | Encerra a prova com uma nota vencedora |
| F10 | Encerra a prova com uma nota perdedora |

## Publicar uma release

`scripts/publish.ps1` gera os pacotes que os jogadores baixam. Ele roda no PowerShell 7.4+
(Windows, Linux ou macOS):

1. Mude a versão em **dois** lugares: `<Version>` no `ExtremeIroningChampionship.csproj` e
   `GameInfo.Version` (mostrada no menu). O script para se os dois não baterem.
2. Rode `./scripts/publish.ps1` na raiz do repositório. Ele roda os testes, publica um build
   Release autocontido por sistema (o jogador não precisa do .NET) e empacota cada um em
   `artifacts/release/<versão>/`.
3. Crie a tag `v<versão>` (por exemplo `v1.1.0`) no GitHub e anexe os pacotes na release.

O padrão são todos os sistemas desktop que o MonoGame suporta: Windows, Linux e macOS, cada um
em x64 e ARM64. Escolha menos com `-Runtimes win-x64, linux-x64`. Builds Release não têm as
teclas de debug (F9/F10). Os pacotes de Windows são `.zip`; os de Linux e macOS são `.tar.gz`,
que guarda a permissão de executar o jogo. O build de macOS não é notarizado pela Apple, então
na primeira abertura o jogador precisa autorizá-lo nos ajustes de privacidade e segurança do
sistema.

O script vem da skill e encontra sozinho o projeto, o nome e a versão. As opções `-Web` e
`-Android` exigem um projeto para a plataforma, que este jogo ainda não tem.
