# Synapse Engine · Genesis 0.1.0

Extraia o ZIP e abra index.html no Edge ou Chrome. No Windows, Synapse.exe abre o editor sem instalação. O executável não tem assinatura digital.

1. Escolha um exemplo ou crie um projeto. Arraste os itens da estrutura para reordenar a interface.
2. Selecione um botão. Escolha a entrada, as operações e a saída. Arraste pelo título dos nós. Para refazer um fio, clique nele e depois nos pinos de origem e destino.
3. Clique em Executar. Salve o projeto .synapse para editar depois. Exportar HTML ou EXE produz um aplicativo independente do editor.

Cada botão executa uma sequência linear. Arquivo e pasta exigem uma operação compatível. O código de barras e o áudio ficam no fim da sequência. Projetos da prévia são aceitos. A prévia antiga não interpreta os fluxos novos.

## Integrações da versão

- Rune Engine — ícones, curvas dos fios e conceito de empacotamento web. O lançador Windows foi escrito em C#.
- EZlabel — Code 128C numérico, sem o recorte de PDFs.
- EZhost e EZbot — detecção local de tipos de projeto a partir da pasta selecionada. Não instala nem executa arquivos.
- EZmysql — validação de porta e montagem de URL local. Não inicia um servidor.
- EZguard — SHA-256 via Web Crypto, sem análise de ameaças.
- EZvoice — adaptação em Web Audio com filtro, compressor e ganho para WAV mono de 48 kHz. Sem o motor nativo de redução de ruído. Arquivos até 32 MB e áudio até cinco minutos.

## Windows e desenvolvimento

O EXE contém um lançador .NET Framework 4.x e uma página offline. Ela é extraída em %LOCALAPPDATA%/Synapse/apps por hash. Usa Edge ou Chrome em janela de aplicativo, com fallback para o navegador padrão. Não inclui navegador nem compilação nativa das operações. O ícone da janela pode seguir o navegador.

Para reconstruir os executáveis com Node.js moderno e .NET Framework em Windows x64, use `node build.cjs`. Para testar, execute `node test.cjs` com Edge instalado ou configure BROWSER_EXE para um navegador Chromium. O código do editor e do runtime está em index.html. O build substitui a constante STUB pela compilação de Launcher.cs.
