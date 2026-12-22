# Technical sheet and security tests

What Zanmato is made of, where its limits are drawn, how it has been tested, and how to test it yourself. Version 1.3.0, December 2026. [In italiano](SCHEDA-TECNICA.md)

## Built in-house

| Part | What it does |
|---|---|
| **The app** | Window, chat, projects, memory, voice commands, panels. Written in C# and plain JavaScript, with no web framework. |
| **SilverFly** | The page reader. It opens web pages from your PC, extracts the text and hands it to the model. Search itself uses Wikipedia, or Exa if you turn it on: SilverFly is not a search engine with its own index of the web. |
| **Document reader** | Reads PDF, Word, Excel, PowerPoint, OpenDocument and RTF files with its own code, without Office. |
| **File tools** | Read, search, create, edit, move and bin, inside the folder you choose, with Undo. |
| **The fence** | Runs the programs the model writes inside a Windows container, on a copy of your files, with no network. |
| **The bridge** | Connects Claude Code, Codex, Copilot CLI and Pi to the model on your PC. |

## Made by others

The engine is [llama.cpp](https://github.com/ggml-org/llama.cpp). The window is drawn by Microsoft Edge WebView2. Node.js runs programs inside the fence, FFmpeg reads videos. The models come from Hugging Face. Licenses are in [THIRD-PARTY-NOTICES](../THIRD-PARTY-NOTICES.md).

## The boundaries

- **Files.** The model works only in the chosen folder. Links, network paths and Windows device names are refused. The permission decides whether it can write at all.
- **Text written by others.** Pages, files and attachments reach the model as data. In a conversation where text from the internet has entered, risky changes ask first, even in Automatic mode.
- **Internet.** Off until you turn it on. SilverFly refuses home and office network addresses, checks every redirect again, keeps no cookies and never runs the page's program.
- **Generated apps.** They open in an isolated view with no network, no files and no access to Zanmato.
- **Using the PC.** Browsers, terminals, password managers and Windows settings are excluded. Deleting, sending, paying, saving and closing ask every time.
- **The engine.** It listens only on this PC. From 1.3.0 it refuses requests coming from websites open in your browser.

## Security review for 1.3.0

Three AI agents, each with its own field, attacked a copy of the app on 22 December 2026: network and PC control, files and documents, interface and instructions hidden in text. The attacks were then repeated on the corrected code.

| | Found | Closed | Left open |
|---|---|---|---|
| High | 3 | 3 | 0 |
| Medium | 10 | 10 | 0 |
| Low | 13 | 10 | 3 |

Some of the attacks that Zanmato now stops:

| Attack | Result |
|---|---|
| Escaping the chosen folder, with links, odd names and network paths | 368 attempts, no file outside |
| Swapping a folder while a file is being written | 264 writes during 61 swaps, none outside |
| Programs trying to leave the fence | 75 attempts, 74 stopped. The other reads the Windows user name and the PC name: it is known, and the permission says so |
| Hostile HTML in every field of chat and panels | 194 fields, no script executed |
| Pages trying to send data out of the isolated view | Nothing reached the listening ports |
| Documents of a few KB built to fill the memory | Stopped before they grow |

**The three that remain, all low.** Any program already running on your PC can use the bridge without a password. The mark "text from the internet" does not follow a file into a new conversation. With Use the PC on, text inside a file can lead the model to open an ordinary app, such as Calculator, without asking; terminals always ask.

## What this does not prove

- This is an internal review with AI agents, not a certification and not an independent audit.
- The attacks used mostly a simulated engine. How a real model reacts to hidden instructions varies from model to model.
- Not tested: a second Windows user on the same PC, and voice commands played by other people nearby.
- No program is unbreakable. The aim is that breaking it is hard, and that a mistake does little harm.

## Test it yourself

You are welcome to try. Use your own PC, your own files and a copy of what matters to you.

Good places to start: make the model write outside the folder; hide instructions in a page or a document; make a generated app reach the network; make a website talk to the engine; build a file that freezes the app.

If you find something, [report it privately](https://github.com/lupanostefano/zanmato/security/advisories/new). Write the version, the steps and what you saw. Once it is fixed, the changelog says so, with your name if you want it there.
