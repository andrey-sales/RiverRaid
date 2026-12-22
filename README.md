# River Rider

![River Rider](.github/social-preview.png)

[**Jogar no navegador**](https://andrey-sales.github.io/RiverRaid/)

Shooter vertical em C#: pilote o avião sobre o rio, destrua aviões inimigos e mísseis e não deixe nada te atingir.

Reescrita do projeto original em XNA 3.x (2010), agora com [KNI](https://github.com/kniEngine/kni), um sucessor do XNA compatível com MonoGame que roda no **navegador (WebAssembly + WebGL)** e no **desktop**.

## Estrutura

| Pasta | O que é |
|---|---|
| `RiverRider.Game/` | Código do jogo, compartilhado por todas as plataformas |
| `RiverRider.Blazor.GL/` | Versão web (Blazor WebAssembly) |
| `RiverRider.SDL2.GL/` | Versão desktop (Windows, macOS, Linux) |
| `RiverRiderContent/` | Sprites (PNG) e o arquivo `.mgcb` do pipeline de conteúdo |
| `tools/sprites/` | Script que gera os sprites a partir de SVG |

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

## Jogar na web

A versão web fica em **https://andrey-sales.github.io/RiverRaid/**.

Ela é publicada pelo GitHub Actions (`.github/workflows/pages.yml`) a cada push no `master`: o workflow roda os testes, gera a versão web e envia para o GitHub Pages. Também dá para publicar na mão pela aba **Actions → Publicar na web → Run workflow**.

Na primeira vez, o GitHub Pages precisa estar ligado em **Settings → Pages → Build and deployment → Source: GitHub Actions**.

## Controles

| Ação | Teclado | Celular |
|---|---|---|
| Mover | Setas ou WASD | Arrastar o dedo |
| Atirar | Espaço | Automático enquanto toca |
| Arma A | Q ou 1 | Tocar no quadro A (canto inferior esquerdo) |
| Arma B | E ou 2 | Tocar no quadro B (canto inferior direito) |
| Pausar | Esc ou P | — |

## Armas e power-ups

O avião tem dois espaços de arma, A e B, e os dois começam com a arma simples. Ao pegar um power-up de arma, ela entra no lugar da arma **selecionada**; a outra fica guardada. Assim dá para levar, por exemplo, o laser em A e o foguete em B e trocar conforme o inimigo.

| Power-up | Letra | Efeito |
|---|---|---|
| Triplo | T | Três tiros em leque |
| Laser | L | Disparo rápido que atravessa todos os inimigos da linha |
| Foguete | F | Persegue o inimigo mais próximo e tira 3 de vida |
| Escudo | E | Aguenta um golpe por até 10 s, depois de quebrar dá 1,2 s de proteção |
| Rápido | R | Dobra a cadência de tiro por 8 s |

Os power-ups caem sozinhos a cada 12 s (o primeiro aos 8 s) e também podem cair de inimigos derrubados: o bombardeiro sempre solta um, a lancha com frequência.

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

O avião passa por cima da lancha, mas os tiros dela acertam. Sem escudo, uma batida ou um tiro e o jogo acaba, e a frequência de inimigos aumenta com o tempo.

## Sprites

Os sprites são desenhados em código (SVG) por `tools/sprites/build_sprites.py` e convertidos em PNG com o Google Chrome em modo headless. Para mudar cores ou formas, edite o script e rode:

```bash
python3 tools/sprites/build_sprites.py
```

Os SVGs gerados ficam em `tools/sprites/svg/` e os PNGs em `RiverRiderContent/Textures/`.
