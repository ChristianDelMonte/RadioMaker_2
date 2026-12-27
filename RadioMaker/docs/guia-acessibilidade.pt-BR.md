# RadioMaker — Guia de teclado e VoiceOver

Este guia ajuda a operar o RadioMaker com teclado e leitores de tela. Os nomes dos controles seguem o idioma da interface. A navegação com VoiceOver no macOS ainda precisa de validação prática.

## Organização da janela

- A barra superior contém os menus, os controles de transporte e os indicadores de processamento, transmissão e áudio.
- O painel esquerdo reúne eventos, programados, playlists e outras abas.
- O painel central contém os carts e outras abas de trabalho.
- O painel central inferior contém os visualizadores e os logs.
- O painel direito contém o explorador de arquivos e outras abas, como a biblioteca.
- Os painéis **Em reprodução** e **Próximo** mostram a reprodução atual e a próxima entrada.

## Atalhos do RadioMaker

| Tecla | Ação |
| --- | --- |
| Tab / Shift+Tab | Avançar / voltar o foco. |
| F10 | Abrir o primeiro menu da barra superior. No Mac, pode ser necessário usar Fn+F10. |
| Ctrl+Shift+P (Windows/Linux) ou Cmd+Shift+P (Mac) | Focar uma aba de playlist. Pressione novamente para percorrer as playlists abertas. Não inicia a reprodução. |
| Ctrl+Shift+Enter (Windows/Linux) ou Cmd+Shift+Enter (Mac) | Iniciar a playlist escolhida pelo atalho anterior, a partir da faixa selecionada ou da primeira faixa. |
| Ctrl+Shift+X (Windows/Linux) ou Cmd+Shift+X (Mac) | Parar a playlist escolhida pelo atalho de foco. |
| Ctrl+Shift+C (Windows/Linux) ou Cmd+Shift+C (Mac) | Abrir o RMCast. |
| Setas esquerda/direita em uma aba | Selecionar a aba vizinha. Home/End selecionam a primeira/última. |
| Enter / Espaço em uma aba | Selecionar a aba. |
| F2 em uma aba | Renomear. Enter confirma e Esc cancela. |
| Setas em uma lista | Mover a seleção. |
| Enter na biblioteca | Fazer a pré-escuta da faixa selecionada. |
| Enter na playlist, em programados ou encadeadores | Abrir o editor do item selecionado. |
| Alt+Seta para cima/baixo na playlist | Mover a faixa selecionada para cima/baixo. |
| Enter no explorador | Abrir a pasta selecionada ou executar a ação do arquivo selecionado. |
| Enter / Espaço em um cart | Disparar o áudio atribuído ao botão. |
| Setas em um controle giratório ou de nível focado | Ajustar em passos pequenos. Page Up/Down e Home/End oferecem passos maiores e limites nos controles giratórios do RadioMaker. |

Para operar o processamento, foque os botões **Fade In/Out**, **Crossfade**, **Auto-Trim** e **Normalization**. Cada botão tem um nome acessível próprio e pode ser alternado com Espaço. Os parâmetros ficam em Configurações. Nos controles de nível, use as setas com o controle focado; habilite a opção correspondente quando necessário.

## VoiceOver no Mac

1. Ative o VoiceOver com Cmd+F5 (ou a combinação configurada no macOS). Nas configurações de teclado do macOS, habilite a navegação pelo teclado para percorrer os controles.
2. A tecla VO normalmente corresponde a Control+Option. Use VO+setas para explorar e VO+Shift+seta para baixo para interagir com um grupo. VO+Shift+seta para cima encerra a interação.
3. Use VO+Espaço para acionar um botão anunciado. Para uma lista, interaja com o grupo quando necessário e percorra os itens com as setas.
4. Para criar uma playlist, use o menu Arquivo ou o botão de adicionar abas. Na playlist, use **Adicionar arquivos** para escolher vários arquivos sem arrastar. Use o atalho de foco da tabela acima para voltar à playlist.
5. Para transmitir, abra o RMCast pelo atalho ou pelo botão RMCast na barra superior. Preencha os dados de conexão e acione **Conectar**. O indicador informa o estado da transmissão.

Os atalhos do sistema e do VoiceOver podem variar conforme a configuração do Mac. Se um atalho for interceptado pelo sistema, use Tab ou navegue pelos menus.

## RMWave

Os atalhos abaixo se aplicam à janela do editor. Os atalhos de edição exigem um clipe ou intervalo selecionado quando indicado.

| Tecla | Ação |
| --- | --- |
| Ctrl+N / Ctrl+O / Ctrl+S | Novo / abrir / salvar projeto. |
| Ctrl+E / Ctrl+Shift+E | Exportar mixagem / seleção. |
| Ctrl+D | Duplicar o clipe selecionado. |
| Delete | Excluir o clipe ou a seleção. |
| Ctrl+B | Dividir o clipe no cursor. |
| Ctrl+R | Gravar áudio. |
| Espaço | Reproduzir ou pausar. |
| M | Adicionar marcador. |
| Home / End | Ir ao início / fim. |

Esses atalhos usam Control no código do RMWave. Em campos de texto, os atalhos do editor não são processados. O sistema pode usar Delete/Fn+Delete de forma diferente no teclado do Mac.

## Relatar dificuldades

Informe a versão do RadioMaker e do macOS, o idioma, o modelo do Mac, o leitor de tela e os passos para reproduzir o problema. Inclua o nome anunciado e o controle esperado. Não inclua senhas de transmissão.
