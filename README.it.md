<div align="center">

<img src="grafica/testa-it.jpg" alt="Zanmato, di Stefano Lupano: l'IA sulla tua scheda video. Un interruttore: acceso, spento." width="900">

<br><br>

[![Scaricalo gratis dal Microsoft Store](https://img.shields.io/badge/Scaricalo_gratis_dal_Microsoft_Store-f5f1e7?style=for-the-badge&logoColor=0b0d0e)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

![Windows 10 e 11](https://img.shields.io/badge/Windows-10_e_11-1b1f20)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/schede-NVIDIA%2C_AMD%2C_Intel-1b1f20)
![Gratis](https://img.shields.io/badge/prezzo-gratis-1b1f20)

### L’IA locale, con un interruttore.

Scegli un modello e premi ON: gira sul tuo PC. Premi OFF e la memoria torna libera.<br>
Nessuna riga di comando, nessun account, nessun abbonamento.

**Progettato e costruito da [Stefano Lupano](https://github.com/lupanostefano)** · [Read it in English](README.md)

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on-it.png" alt="Riassunto: il modello è acceso, con la memoria usata su ogni scheda"></td>
<td width="33%"><img src="docs/models-it.png" alt="Modelli: le versioni di un modello di Hugging Face con il loro peso"></td>
<td width="33%"><img src="docs/tweak-it.png" alt="Tweak: i valori, la memoria su ogni scheda e la velocità misurata"></td>
</tr>
<tr>
<td align="center"><b>Un interruttore</b><br>Cosa è acceso e quanta memoria occupa</td>
<td align="center"><b>I tuoi modelli</b><br>I file che hai già e il catalogo Hugging Face</td>
<td align="center"><b>Tweak</b><br>Spiegazioni semplici e velocità misurata</td>
</tr>
</table>

<sub>Zanmato parla italiano e inglese.</sub>

## Per iniziare

1. Installa Zanmato dal [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). È gratuito e include tutto il necessario, in circa 770 MB.
2. Scegli un modello. Zanmato consiglia quello più adatto alla tua scheda video, a partire da 3 GB.
3. Premi ON e scrivi.

Il Microsoft Store è l’unica fonte ufficiale.

## Il prodotto

**La memoria video torna tua.** Un modello locale occupa molti gigabyte anche quando non lo usi. OFF li restituisce a giochi, render e montaggio. ON riporta il modello.

**Nessuna riga di comando.** [llama.cpp](https://github.com/ggml-org/llama.cpp), uno dei motori di riferimento per l’IA locale, è già integrato e configurato.

**Tutto in vista.** La memoria usata su ogni scheda, lo spazio preso dagli altri programmi, la velocità misurata. Se qualcosa non va, una spiegazione in parole semplici.

**I modelli che hai già.** Zanmato riconosce i file GGUF compatibili di Ollama, LM Studio, Jan e Hugging Face e li usa dove sono. Nessuna seconda copia.

**Un catalogo che conosce il tuo PC.** Tendenze, novità e categorie di Hugging Face, con il peso reale di ogni modello e la versione più adatta al tuo PC.

**Ogni valore, spiegato.** Tweak dice a cosa serve ogni impostazione. Un pulsante misura la velocità reale.

**Su misura.** Vista Semplice o Completa, finestra compatta o larga, cinque temi, il carattere che preferisci.

## La chat

<img src="docs/chat-it.png" alt="La chat: una domanda, la risposta con il codice e il contatore del contesto. Risposta generata in locale da Qwen3.8 27B" width="900">

- **Allegati.** PDF, Word, Excel, PowerPoint, OpenDocument, RTF, testo, codice e immagini. Di ogni file vedi il peso in token prima dell’invio.
- **Contesto sotto controllo.** Quanti token usa la conversazione e che cosa li occupa. Quando si riempie puoi riassumere, e annullare il riassunto.
- **Confronto fianco a fianco.** Cambia un valore in Tweak: stessa domanda, nuova risposta, velocità misurata.
- **Ragionamento su misura.** Se il modello ha più livelli di ragionamento, li scegli dalla chat. Zanmato ricorda la scelta per ogni modello.
- **Immagini per ogni modello.** Se il tuo non vede, un altro modello sul tuo PC guarda foto e video e gli descrive che cosa c’è.
- **Ripresa della risposta.** Se il motore si ferma a metà, il testo resta e la risposta riprende da lì.

Le conversazioni sono salvate solo sul tuo PC e si cancellano una per una.

## Oltre la risposta

<img src="docs/app-it.png" alt="La chat a sinistra e Luna, un’app delle fasi lunari scritta dal modello, già in funzione a destra. App scritta in locale da Qwen4 35B" width="900">

Scegli una cartella e il modello ci lavora: legge, cerca, crea, modifica, sposta. Ogni modifica mostra che cosa è cambiato e si può annullare.

- **Lavori lunghi.** Fino a 150 operazioni sui file per ogni richiesta. Se la memoria del modello si riempie, i risultati più vecchi fanno spazio. Quando si ferma, dice che cosa ha fatto e che cosa resta.
- **Progetti.** Una cartella, le sue regole, le sue conversazioni. Di’ «ricorda che…» e lo sapranno tutte.
- **App, accanto alla chat.** Descrivi un’app: quando è pronta si apre lì accanto e la provi subito. È isolata, senza internet e senza i tuoi file.
- **Collaudo prima del «fatto».** Prima di consegnarti un’app, Zanmato la apre in una prova nascosta. Se il programma si rompe, il modello vede l’errore e può correggerlo.
- **Programmi alla prova.** Il modello può eseguire i programmi JavaScript della tua cartella per vedere se funzionano davvero, in una copia chiusa dei file e senza internet.

## Decidi tu cosa può fare

<img src="docs/permessi-it.png" alt="Cosa può fare il modello: ogni funzione ha il suo interruttore, con quello che permette e la memoria che occupa" width="900">

Sette interruttori nella chat. Ognuno dice che cosa permette, quanto costa in memoria e se qualcosa esce dal PC.

| | |
|---|---|
| **File** | Lavora solo nella cartella che scegli: liberamente, con la tua conferma o in sola lettura. Per il Cestino e gli script chiede sempre. Fuori può soltanto leggere, se glielo permetti. |
| **Ragiona** | Quanto il modello riflette prima di rispondere. |
| **Immagini** | Foto e video, anche con un modello che non vede. |
| **Internet** | Spento finché non lo accendi. Prima di ogni ricerca vedi le parole esatte e dici sì o no. |
| **Usa il PC** | Spento finché non lo accendi. Scrivi *apri Spotify* o *alza il volume* e Zanmato lo fa, anche con il modello spento. Con un modello acceso può usare un’app al posto tuo: chiede prima di ogni app nuova, e ogni volta per eliminare, inviare, pagare, salvare o chiudere. |
| **Prova i programmi** | Spento finché non lo accendi. Mostra il file e chiede prima di eseguirlo. |
| **Istruzioni** | Le tue regole e quelle del progetto, compresi i file AGENTS.md e CLAUDE.md. |

## La voce

<img src="docs/voice-it.png" alt="Comandi a voce in Opzioni: tieni premuto Ctrl destro" width="280" align="right">

Tieni premuto **Ctrl destro** e parla. Zanmato scrive quello che dici dove si trova il cursore, oppure esegue: *apri YouTube*, *scorri giù*, *nuova scheda*, *copia*, *annulla*, *alza il volume*.

I comandi funzionano in italiano e in inglese, la dettatura in circa 30 lingue. Il riconoscimento avviene sul tuo PC, con un modello di circa 1 GB scaricato una sola volta.

L’ascolto continuo è facoltativo e vale solo per i comandi.

<br clear="right">

## Per i tuoi strumenti

Quando è acceso, Zanmato offre un indirizzo compatibile con OpenAI, raggiungibile solo dal tuo PC:

```text
http://127.0.0.1:8080/v1
```

Se la porta 8080 è occupata, Zanmato ne sceglie un’altra e la mostra in Opzioni.

La scheda **Harness** trova gli agenti da terminale installati, OpenCode, Claude Code, Codex, GitHub Copilot CLI e Pi, e li collega al modello locale. Gli interruttori decidono che cosa può fare il modello: vedere immagini, navigare, modificare file, eseguire comandi.

## Requisiti

Windows 10 (versione 1809 o successiva) o Windows 11, a 64 bit. Più memoria video ha la scheda, più grande può essere il modello.

| Memoria video | Modello consigliato | Da scaricare |
|---|---|---|
| 4 GB o più | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF) | 3,0 GB |
| 8 GB o più | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF) | 5,8 GB |
| 12 GB o più | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf) | 7,2 GB |
| 24 GB o più | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF) | 17,5 GB |

Tutti leggono le immagini e hanno licenza Apache 2.0. Senza scheda video Zanmato usa il processore, a velocità inferiore.

## Privacy verificabile

Nessun account, nessuna pubblicità, nessuna raccolta di dati.

- **Scollega la rete.** Con il modello già scaricato, chat e voce continuano a funzionare.
- **Osserva il microfono.** Windows mostra un’icona accanto all’orologio ogni volta che un programma ascolta.
- **Leggi l’informativa.** [PRIVACY.md](PRIVACY.md) elenca ogni caso in cui qualcosa passa da internet, e chi lo riceve.

## Domande

<details>
<summary><b>È davvero gratuito?</b></summary><br>

Sì, a casa e al lavoro. Nessun periodo di prova, nessuna versione a pagamento, nessuna funzione bloccata. Chi vuole sostenere il progetto può [offrire un caffè](https://ko-fi.com/hikari22).

</details>

<details>
<summary><b>Come si aggiorna?</b></summary><br>

Da solo, dal Microsoft Store, quando il modello è spento e la finestra è chiusa. Con gli aggiornamenti automatici disattivati, o con una connessione a consumo, Zanmato avvisa soltanto. Le novità sono nel [registro delle versioni](CHANGELOG.md), in inglese.

</details>

<details>
<summary><b>Convive con Ollama, LM Studio e Jan?</b></summary><br>

Sì. Zanmato usa il proprio motore accanto a loro e riutilizza i modelli già scaricati, quando il formato lo permette. Non controlla quei programmi.

</details>

<details>
<summary><b>Il codice è pubblico?</b></summary><br>

No, per scelta. Zanmato può aprire il microfono, premere tasti e avviare programmi: la provenienza di ogni copia deve essere una sola, il Microsoft Store, verificata e firmata. Il motore che esegue i modelli, [llama.cpp](https://github.com/ggml-org/llama.cpp), è aperto e leggibile da chiunque.

Le versioni fino alla 1.1.0 sono uscite con licenza GPLv3. Tutte le condizioni sono in [una pagina](LICENSE.md).

</details>

<details>
<summary><b>Note e limiti</b></summary><br>

- **Modelli.** Le risposte sono generate da un modello e possono contenere errori. I modelli piccoli sbagliano più spesso, soprattutto con le immagini, nell’uso delle app e nel crearne di nuove. Per segnalare un problema: **Opzioni → Segnala**.
- **Schede video.** Zanmato è verificato su NVIDIA GeForce RTX. Le schede AMD e Intel sono supportate dal motore, ma non ancora verificate: [ogni esperienza è utile](https://github.com/lupanostefano/zanmato/issues/new/choose).
- **Internet.** Le parole approvate vanno al servizio di ricerca Exa, che può usarle anche per addestrare i suoi modelli. Il resto della conversazione resta sul PC.
- **Prova i programmi.** Se scegli «Sempre» per una cartella, Zanmato non chiede più per quella cartella. Un programma in prova può vedere il nome utente di Windows e il nome del PC. Non ha accesso a internet.
- **Usa il PC.** Browser, terminali, gestori di password e impostazioni di Windows sono esclusi.
- **File.** Il permesso finisce quando chiudi Zanmato. Solo i progetti lo conservano.
- **Documenti.** I PDF scansionati contengono immagini, non testo. Dei video vengono letti alcuni fotogrammi, senza audio.
- **Voce.** Con l’ascolto continuo anche altre voci vicine possono impartire comandi. Windows non permette la dettatura nelle finestre aperte come amministratore.
- **Altri programmi.** Quelli sul tuo PC possono usare l’indirizzo locale senza password. La scheda Harness riguarda i programmi da terminale, non le app e le estensioni di VS Code, e avvisa quando il contesto del modello è troppo piccolo.
- **Formati.** Alcuni formati di Ollama non si aprono con llama.cpp.

</details>

## Chi c’è dietro

Zanmato è progettato, costruito e firmato da **[Stefano Lupano](https://github.com/lupanostefano)**, con l’aiuto di strumenti di IA. Fa parte di [Hikari Hasegawa](https://github.com/lupanostefano/hikarihasegawa), una collezione di programmi gratuiti, locali e privati, insieme a [VersoCon](https://github.com/lupanostefano/versocon), che converte i file senza caricarli da nessuna parte, e [Gravitone](https://github.com/lupanostefano/Gravitone), un vero Dock per Windows 11.

Due principi. **Misurato, non promesso**: Zanmato mostra la velocità e la memoria del tuo PC, non quelle di una scheda tecnica. **È tuo**: funziona con i file e i programmi che hai già, e puoi smettere di usarlo quando vuoi.

Una stella qui, o una recensione sul [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV), aiuta altre persone a trovarlo.

## Crediti

[llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org), [Playwright MCP](https://github.com/microsoft/playwright-mcp) e, per la voce, [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) del gruppo Qwen. Le licenze sono in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

Copyright © 2026 Stefano Lupano.
