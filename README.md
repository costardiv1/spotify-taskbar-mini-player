# Mini player do Spotify para a barra de tarefas

Um player pequeno do Spotify dentro da barra de tarefas do Windows 11, com fila de reprodução, mixer de volume por app e aviso de Caps Lock.

*[English below](#english)*

![A fila aberta acima do player, com músicas de exemplo](imagens/fila.png)

## Baixar

1. Baixe o `SpotifyMiniPlayer.exe` na [página da última versão](https://github.com/costardiv1/spotify-taskbar-mini-player/releases/latest).
2. Coloque em uma pasta só dele, porque ele guarda ao lado a última música e as preferências.
3. Abra o arquivo. O player aparece na barra de tarefas, sem instalação.

O programa não tem assinatura digital, então o Windows pode mostrar "O Windows protegeu o computador". Para abrir, clique em **Mais informações** e depois em **Executar assim mesmo**. Se preferir, confira o código e [compile você mesmo](#como-compilar).

Para remover, desmarque "Iniciar com o Windows" no menu do botão direito, feche o player e apague a pasta.

## O que faz

- **Player na barra:** capa, título, artista e botões de anterior, tocar/pausar e próxima. Títulos longos deslizam.
- **Fica sempre lá:** com o Spotify fechado, mostra a última música. O botão de tocar abre o Spotify minimizado e começa a música.
- **Fila:** clique na música para ver as próximas. Clique em uma delas para tocar.
- **A seguir:** um cartão mostra a próxima música pouco antes de a atual acabar.
- **Mixer de volume:** o botão de som da barra abre o volume de cada app. A roda do mouse em cima dele muda o volume geral.
- **Teclas de bloqueio:** um aviso aparece ao ligar ou desligar Caps, Num ou Scroll Lock.
- **10 idiomas:** português, inglês, espanhol, francês, alemão, italiano, russo, japonês, coreano e chinês simplificado.

Cada função pode ser desligada no menu do botão direito do player. É lá também que ficam o idioma e a opção de iniciar com o Windows.

## Requisitos

- Windows 11, 64 bits
- Spotify para computador. A fila e o cartão "A seguir" precisam da versão da **Microsoft Store**, porque usam o `spotify_cli.exe` que vem com ela.

## Como compilar

O projeto usa o compilador C# que já vem no Windows. Só precisa do [SDK do Windows](https://developer.microsoft.com/windows/downloads/windows-sdk/) instalado.

```powershell
powershell -ExecutionPolicy Bypass -File .\compilar.ps1
```

Isso gera o `SpotifyMiniPlayer.exe`.

## Esconder um programa do mixer

Crie o arquivo `ocultos-no-mixer.txt` ao lado do programa, com o nome de um `.exe` por linha, e abra o player de novo.

## Limitações

- Testado em um só computador, com o Windows em português, a barra embaixo e os ícones no centro.
- Em outros idiomas do Windows, o botão de som pode não ser reconhecido. Nesse caso ele continua abrindo o painel normal do Windows.
- Uma atualização do Windows pode mudar a barra de tarefas e quebrar o encaixe do player.
- As traduções ainda não foram revisadas por falantes nativos. Correções são bem-vindas em [`Lang.cs`](Lang.cs).

Se algo falhar, o registro de erros fica em `%TEMP%\SpotifyMiniPlayer.log`.

## English

A small Spotify player that lives in the Windows 11 taskbar, with the playback queue, a per-app volume mixer and Caps Lock notices. The interface is available in 10 languages and follows your Windows language.

- **Download** `SpotifyMiniPlayer.exe` from the [latest release](https://github.com/costardiv1/spotify-taskbar-mini-player/releases/latest), put it in its own folder and open it. It isn't code-signed, so Windows may show a "Windows protected your PC" warning: click **More info**, then **Run anyway**.
- **Requires** 64-bit Windows 11 and the Spotify desktop app. The queue and the "Up next" card need the **Microsoft Store** version of Spotify.
- **Build** with `powershell -ExecutionPolicy Bypass -File .\compilar.ps1`. You need the Windows SDK installed.
- **Settings** are in the player's right-click menu.
- **Tested** on a single PC, with Windows in Portuguese and centered taskbar icons.

## Aviso

Projeto independente, sem vínculo com o Spotify nem com a Microsoft. Spotify é marca registrada da Spotify AB.

*Independent project, not affiliated with or endorsed by Spotify or Microsoft. Spotify is a trademark of Spotify AB.*

## Licença

[MIT](LICENSE)
