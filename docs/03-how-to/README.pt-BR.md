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

## Gerar as versões de navegador e Android

As duas compilam os mesmos arquivos do jogo de desktop; cada projeto só acrescenta um ponto de
entrada e uma classe de plataforma. Elas não estão na solution, porque precisam de ferramentas
extras e o jogo de desktop não.

### Navegador

**Usa:** o projeto `src/ExtremeIroningChampionship.Web`, o .NET compilado para WebAssembly e uma prévia do
MonoGame, a primeira com suporte à web.

**Instale**, só uma vez (o `dotnet-serve` é um pequeno servidor web para testar):

```bash
dotnet workload restore src/ExtremeIroningChampionship.Web/ExtremeIroningChampionship.Web.csproj
dotnet tool install -g dotnet-serve
```

**Gere e teste:**

```bash
dotnet publish src/ExtremeIroningChampionship.Web -c Release -o artifacts/web
dotnet serve -d artifacts/web/wwwroot -p 8080
```

Abra `http://localhost:8080`. Abrir o `index.html` direto do disco não funciona. Para publicar,
envie o conteúdo de `artifacts/web/wwwroot` para o itch.io ou o GitHub Pages como está. Os saves
ficam no navegador do jogador.

### Android

**Usa:** o projeto `src/ExtremeIroningChampionship.Android`, o MonoGame estável, o Android SDK e um JDK. O Visual
Studio não é necessário.

**Instale**, só uma vez. O segundo comando baixa o Android SDK e o JDK para `C:\android` e aceita
as licenças do Android; os dois últimos dizem ao build onde eles estão. No Linux e no macOS, troque
as pastas e defina as duas variáveis no seu shell.

```powershell
dotnet workload install android
dotnet build src/ExtremeIroningChampionship.Android -t:InstallAndroidDependencies -f net10.0-android "-p:AndroidSdkDirectory=C:\android\sdk" "-p:JavaSdkDirectory=C:\android\jdk" -p:AcceptAndroidSDKLicenses=True
[Environment]::SetEnvironmentVariable('ANDROID_HOME', 'C:\android\sdk', 'User')
[Environment]::SetEnvironmentVariable('JAVA_HOME', 'C:\android\jdk', 'User')
```

Depois, abra um novo terminal. Se você usa o Visual Studio, a carga de trabalho "Desenvolvimento de
interface do usuário de aplicativo multiplataforma do .NET" substitui este passo.

**Gere e teste**, com um celular conectado (depuração USB ligada) ou um emulador aberto:

```bash
dotnet build src/ExtremeIroningChampionship.Android -t:Run
```

Para ter um `.apk` e copiar para o celular, use `./scripts/publish.ps1 -Android`
([Publicar uma release](#publicar-uma-release)).

Para atender outro sistema, implemente `Platforms/IGamePlatform.cs` em um projeto como esses.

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

O script vem da skill e encontra sozinho o projeto, o nome e a versão. `-Web` acrescenta a
versão de navegador em `.zip` e `-Android` acrescenta um `.apk`, assinado com a chave de debug
do computador que o gera: o celular só atualiza o jogo se o `.apk` novo tiver a mesma chave.
