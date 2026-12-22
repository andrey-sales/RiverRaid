# River Rider

Shooter vertical em C#: pilote o avião sobre o rio, destrua aviões inimigos e mísseis e não deixe nada te atingir.

![Prévia do jogo](docs/preview.png)

Reescrita do projeto original em XNA 3.x (2010), agora com [KNI](https://github.com/kniEngine/kni), um sucessor do XNA compatível com MonoGame que roda no **navegador (WebAssembly + WebGL)** e no **desktop**.

## Estrutura

| Pasta | O que é |
|---|---|
| `RiverRider.Game/` | Código do jogo, compartilhado por todas as plataformas |
| `RiverRider.Blazor.GL/` | Versão web (Blazor WebAssembly) |
| `RiverRider.SDL2.GL/` | Versão desktop (Windows, macOS, Linux) |
| `RiverRiderContent/` | Sprites (PNG) e o arquivo `.mgcb` do pipeline de conteúdo |
| `tools/sprites/` | Script que gera os sprites a partir de SVG |
| `legacy/` | Código XNA original, guardado só como referência |

## Como rodar

Requer o [.NET SDK 8](https://dotnet.microsoft.com/download) ou mais novo.

Web (abre em `http://localhost:5259`):

```bash
dotnet run --project RiverRider.Blazor.GL
```

Desktop:

```bash
dotnet run --project RiverRider.SDL2.GL
```

Gerar a versão web para publicar (os arquivos estáticos ficam em `publish/wwwroot`):

```bash
dotnet publish RiverRider.Blazor.GL -c Release -o publish
```

## Controles

| Ação | Teclado | Celular |
|---|---|---|
| Mover | Setas ou WASD | Arrastar o dedo |
| Atirar | Espaço | Automático enquanto toca |
| Pausar | Esc ou P | — |

## Inimigos

Novos inimigos entram conforme a partida avança.

| Inimigo | A partir de | Comportamento | Vida | Pontos |
|---|---|---|---|---|
| Caça | início | Desce reto e rápido | 1 | 10 |
| Míssil | início | Entra pela direita e cruza na diagonal | 1 | 20 |
| Helicóptero | 10 s | Desce em zigue-zague e atira para baixo | 2 | 15 |
| Interceptador | 20 s | Persegue o jogador na horizontal | 1 | 15 |
| Lancha | 30 s | Navega pelo rio e mira no jogador com uma torre | 3 | 25 |
| Bombardeiro | 45 s, depois a cada 35 s | Grande e lento, dispara em dupla | 10 | 60 |

O avião passa por cima da lancha, mas os tiros dela acertam. Uma batida ou um tiro e o jogo acaba, e a frequência de inimigos aumenta com o tempo.

## Sprites

Os sprites são desenhados em código (SVG) por `tools/sprites/build_sprites.py` e convertidos em PNG com o Google Chrome em modo headless. Para mudar cores ou formas, edite o script e rode:

```bash
python3 tools/sprites/build_sprites.py
```

Os SVGs gerados ficam em `tools/sprites/svg/` e os PNGs em `RiverRiderContent/Textures/`.
