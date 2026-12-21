# Synapse Engine 0.2.0 · Integration

**Aviso de segurança** — O Defender sinalizou o Synapse.exe da 0.1.0. Não restaure nem execute essa versão antiga. A causa não foi determinada. Esta versão não inclui o lançador antigo ou binários Windows. O desktop usa Tauri 2 em validação.

## Começar

Extraia o projeto e abra index.html em Edge ou Chrome. Não há instalação obrigatória na edição básica. Em Novo, escolha Condição. Execute com notas 5 e 8. Volte à interface, selecione o botão e clique em Sinapses para abrir o grafo maior.

- Em Livre, arraste os componentes pela área central, use os últimos 16 px à direita para largura ou edite X, Y e largura. A grade é de 8 unidades numa base de 800. No HTML exportado, telas de até 540 px reorganizam o layout em coluna. Na estrutura, arraste para ordenar. Tabelas, gráficos e abas usam uma linha por registro, com campos separados por ponto e vírgula.
- Crie abas de projeto com Novo ou Abrir. Cada projeto tem histórico separado. Salve cada .synapse antes de fechar. Abre projetos da versão anterior e grava o formato 2. Ctrl+S, Ctrl+Z e Ctrl+Y funcionam fora dos campos.
- Conecte um pino de saída e depois o destino. Clique no fio para desconectar. Se ≥ usa a saída amarela para verdadeiro e a vermelha para falso. Informe um valor ou selecione um segundo campo. Ciclos são recusados. Repetir texto é limitado a 100 cópias.
- Guardar e Ler usam nomes locais por clique. Prefixe com @ para compartilhar entre botões durante uma execução. Funções aceita até 16 etapas de texto e cálculo e importa/exporta arquivos .synmod declarativos. Módulos mostra as operações e exporta manifestos. Console mostra o percurso sem registrar valores de entrada.
- Botões aceitam Alt + tecla e evento ao editar a entrada. Câmera e tela usam prévia local com autorização do navegador. Não há transmissão de rede. Pode ser necessário localhost. A troca de projeto interrompe a captura.

## Saídas

Exportar HTML gera uma página independente. API baixa código Node.js para fluxos de texto e números. Revise o arquivo e rode com Node 22 ou mais recente, por exemplo `node Servidor.cjs`. GET http://127.0.0.1:8787/ lista rotas e campos. POST /run/3 recebe application/json com {"2":"bom dia"} para o exemplo Backend. A API é local, sem persistência ou publicação remota. Não aceita requisições com Origin de navegador.

## Motores e testes

- Sem dependências externas, rode `node stage.cjs` e `node test.cjs` no Windows com Edge ou defina BROWSER_EXE. Use `npm start` para servir a edição preparada em 127.0.0.1:8788. O servidor vem de EZhost. Para servir apenas um site local separado, use `node modules/host.cjs pasta-do-site`. Escolha uma pasta dedicada, sem arquivos privados.
- PDF opcional do EZlabel para etiquetas Mercado Livre. Execute `npm install --ignore-scripts`, `npm run pdf` e `npm start`. Na edição equipada, conecte Arquivo → Etiquetas PDF → Saída. O PDF é local ao Studio e não é exportado para HTML/API. Code 128C funciona sem instalação.
- Desktop em desenvolvimento para Windows x64 com Node, Rust MSVC, ferramentas C++ e WebView2. Use `npx --yes @tauri-apps/cli@2 build`. A validação do GitHub não publica instaladores.

## Integrações e limites

Rune inspirou o editor, os ícones, curvas e zoom. EZbot e EZhost identificam projetos por pasta. EZmysql gera a URL local. EZguard calcula SHA-256, sem varredura antivírus. EZvoice usa filtros Web Audio para WAV mono 48 kHz. Sonar estima absorção com quatro números separados por espaços (RT60 em segundos e três dimensões em metros). Os componentes de captura e atalhos usam APIs web. Não há controle Arduino, tracking VRM, streaming para TV, execução de bots, provisionamento MariaDB ou build mobile nativo. A exportação de executáveis de projetos continua desativada.
