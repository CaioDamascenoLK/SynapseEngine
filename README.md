# Synapse Engine 0.1.1 Web

**Aviso de segurança, 21/12/2026.** O Microsoft Defender sinalizou Synapse.exe da versão 0.1.0 no ZIP e em disco. A causa não foi determinada. Não execute nem restaure o pacote anterior. Os binários e a exportação Windows foram retirados da versão atual por precaução. O histórico ainda contém a versão anterior.

A edição web usa index.html e exporta somente HTML e projetos .synapse. Os testes funcionais não constituem uma certificação de segurança.

1. Escolha um exemplo ou crie um projeto. Arraste os itens da estrutura para reordenar a interface.
2. Selecione um botão. Escolha a entrada, as operações e a saída. Arraste pelo título dos nós. Para refazer um fio, clique nele e depois nos pinos de origem e destino.
3. Clique em Executar. Salve o projeto .synapse para editar depois. Exportar HTML produz um aplicativo independente do editor.
Cada botão executa uma sequência linear. Arquivo e pasta exigem uma operação compatível. O código de barras e o áudio ficam no fim da sequência. Projetos da prévia são aceitos. A prévia antiga não interpreta os fluxos novos.
## Integrações da versão
- Rune Engine — ícones, curvas dos fios e conceito de empacotamento web. O lançador Windows foi escrito em C#.
- EZlabel — Code 128C numérico, sem o recorte de PDFs.
- EZhost e EZbot — detecção local de tipos de projeto a partir da pasta selecionada. Não instala nem executa arquivos.
- EZmysql — validação de porta e montagem de URL local. Não inicia um servidor.
- EZguard — SHA-256 via Web Crypto, sem análise de ameaças.
- EZvoice — adaptação em Web Audio com filtro, compressor e ganho para WAV mono de 48 kHz. Sem o motor nativo de redução de ruído. Arquivos até 32 MB e áudio até cinco minutos.

## Desktop em validação

O novo projeto Tauri 2 em src-tauri usa apenas os recursos web locais, sem comandos personalizados nem acesso ao shell. A exportação de projetos continua restrita a HTML. Nenhum instalador está liberado para distribuição.

Para desenvolvimento em Windows com Node, Rust MSVC, ferramentas C++ e WebView2, execute `node test.cjs` e `npx --yes @tauri-apps/cli@2 build`. O script stage.cjs separa o JavaScript dos arquivos HTML para aplicar a política de conteúdo. A compilação não substitui uma análise de segurança.
