<div align="center">

<img src="grafica/testa.jpg" alt="Zanmato: local AI on your own graphics card. One switch: on, off." width="900">

<br><br>

[![Get it from the Microsoft Store](https://img.shields.io/badge/Get_it_from_the_Microsoft_Store-f5f1e7?style=for-the-badge&logoColor=0b0d0e)](https://apps.microsoft.com/detail/9PDPFZQJMQQV)

[![CI](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml/badge.svg)](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10_and_11-1b1f20)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/cards-NVIDIA%2C_AMD%2C_Intel-1b1f20)
[![GPLv3 license](https://img.shields.io/badge/license-GPLv3-1b1f20)](LICENSE)

**Run AI models on your own PC without learning how.**<br>
Install Zanmato, pick a model, press ON. The model runs locally. What your chat app and its tools send elsewhere depends on their settings.

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on.png" alt="Summary: the model is on, with the memory used on each card"></td>
<td width="33%"><img src="docs/models.png" alt="Models showing Hugging Face quantizations and their file sizes"></td>
<td width="33%"><img src="docs/tweak.png" alt="Tweak: settings with plain explanations and a memory estimate"></td>
</tr>
<tr>
<td align="center"><b>One switch</b><br>What is running, and how much memory it takes</td>
<td align="center"><b>Your models</b><br>Local files and the Hugging Face catalog</td>
<td align="center"><b>Tweak</b><br>Plain explanations and memory estimates</td>
</tr>
</table>

## Why you will like it

**Your graphics card is yours again.** A local model keeps many gigabytes of video memory even when you are not using it. Press OFF before a game or a render and the memory is free. Press ON and it comes back.

**No command line.** [llama.cpp](https://github.com/ggml-org/llama.cpp) is one of the best engines for local AI, but it is made of commands and options. Zanmato brings it along, already set up, and puts it behind a switch.

**You see what is going on.** How much memory the model takes on each card, how much other programs take, how fast it is writing, and what went wrong in plain words when something does.

**No second copy of your models.** Zanmato looks in common Ollama, LM Studio, Jan and Hugging Face folders and can use compatible GGUF files in place. Some Ollama formats cannot be opened by llama.cpp.

**Check memory before loading.** Change a setting to see an estimate when your engine and card support it. Actual usage can differ. Then measure the real speed with one button.

**Works with your other programs.** Apps that support a custom OpenAI-compatible chat endpoint can use your local model, and [OpenCode](https://opencode.ai) connects with one click. Claude Code, Codex, GitHub Copilot CLI and Pi are coming with the next version.

**Talk to your PC.** Hold Right Ctrl and speak: Zanmato types what you say where the cursor is, in OpenCode too, or runs the command you said ("open YouTube", "scroll down", "new tab"). The voice is understood on your card, not in the cloud.

**Free, private, no account.** No ads, no subscription, no data collection. The code is here.

## Install

1. Get Zanmato from the [Microsoft Store](https://apps.microsoft.com/detail/9PDPFZQJMQQV). It is free, and both engines, ffmpeg and Node.js are already inside: about 770 MB. Windows keeps it up to date.
2. Open Zanmato, pick a model, press ON.

**What you need.** llama.cpp is already inside, set up and ready: you do not install it. You only download a model, from Zanmato itself, from about 3 GB. A coding agent such as OpenCode is optional: to chat right away, open **Options → Chat in the browser**.

If you use the setup built from this repository instead, you choose the parts:

| Optional part | What it is for | Without it |
|---|---|---|
| **Faster NVIDIA engine** (660 MB download) | An optional acceleration path for GeForce GTX 16, RTX 20, 30, 40, 50 and later | The engine already included works with NVIDIA, AMD and Intel |
| **ffmpeg** | Lets models watch video clips | They still see photos and screenshots |
| **Node.js** | Lets models open and use web pages from OpenCode | Everything else works the same |

<details>
<summary><b>Windows says "Windows protected your PC"</b></summary>

<br>

Windows shows this for programs that are new and not signed with a paid certificate, and Zanmato is not signed yet. Choose **More info**, then **Run anyway**.

You can check the file first. Compare its SHA-256 with `SHA256SUMS.txt` in the release:

```powershell
Get-FileHash .\Zanmato-Setup-1.0.0.exe
```

Or check that GitHub built it from this code:

```powershell
gh attestation verify .\Zanmato-Setup-1.0.0.exe --repo lupanostefano/zanmato
```

</details>

## Which PC do I need?

Windows 10 (version 1809 or later) or Windows 11, 64 bit. A graphics card makes the difference: the more video memory, the larger the model.

| Video memory | Zanmato suggests |
|---|---|
| 4 GB or more | [Qwen3-VL 4B](https://huggingface.co/Qwen/Qwen3-VL-4B-Instruct-GGUF), 3.0 GB to download |
| 8 GB or more | [Qwen3-VL 8B](https://huggingface.co/Qwen/Qwen3-VL-8B-Instruct-GGUF), 5.8 GB to download |
| 12 GB or more | [Gemma 4 12B](https://huggingface.co/google/gemma-4-12B-it-qat-q4_0-gguf), 7.2 GB to download |
| 24 GB or more | [Qwen3.8 27B](https://huggingface.co/unsloth/Qwen3.8-27B-GGUF), 17.5 GB to download |

All of them can see images and have a free license (Apache 2.0). Other chat models must be in a GGUF format supported by the bundled llama.cpp build. Images require a compatible projector. Without a graphics card Zanmato runs on the processor: it works, only slower.

## Find a model on Hugging Face

Open **Models → On this PC** for local files. Under **Hugging Face**, pick a suggestion or search by name or author. Search without a name to explore. Sort by downloads, likes or last update. Category, minimum likes and declared language narrow the first 40 results. Categories are estimates based on names, tags and available files.

Expand a result to compare **quantizations**. More bits generally preserve more detail and take more space. Pick one version and, for images, a matching projector. The size filter includes both files. The free video memory option uses the card with the most free memory when the list opens. Allow extra room for context and the engine.

Search supports public GGUF files at the repository root with verifiable sizes and SHA-256 checksums. Split models and gated repositories are excluded. Check the publisher and license before downloading. Checksums verify the files against the selected revision. They do not guarantee safety or compatibility.

**Test the model locally** starts the engine if necessary and leaves it on. Zanmato checks chat, an image if supported, and a sample tool call without executing a tool. **Add to OpenCode after testing** requires a chat response. It backs up an existing configuration before editing, preserves the default model and permissions, and adds only the selected model. Existing entries are left alone. Check **Harness** if a model is hidden or needs changes.

## Use it from your other programs

When it is ON, Zanmato answers at this address, only from your PC:

```text
http://127.0.0.1:8080/v1
```

For a quick first conversation, open **Options → Chat in the browser**. In a compatible chat app, set this as the base URL and select the model ID returned by `/v1/models`. Zanmato itself is a control panel. Closing its window can leave the server running. Press **OFF** to release the model. Other programs on this PC can access the local API without a password. If port 8080 is already taken, Zanmato picks another one: you find it, with a button to copy it, under Options. Update existing clients if you change ports.

**OpenCode.** The Harness tab connects it to your models and lets you decide, with switches, what each model may do: see images, watch videos, browse the web, change files, run commands. Each switch says what it does and what to watch out for.

**Claude Code, Codex, GitHub Copilot CLI and Pi: coming with the next version.** They are in the code here, not yet in the version you get from the Microsoft Store, which connects OpenCode only. The Harness tab will find the ones on your PC and offer the same kind of switches.

OpenCode is connected in its own configuration file. These four are opened from Zanmato with **Open in a folder**: Zanmato writes its own files and passes them to the program, so the same program opened the usual way keeps its account, its models and its settings. Codex also needs one extra profile next to its configuration, `zanmato.config.toml`; **Disconnect** removes it. A small bridge inside Zanmato, reachable only from this PC, translates what each program sends into what llama.cpp accepts, and removes the tools you turned off. **Test** opens the real program and has it read a file.

What to know:

- It covers the terminal programs. Desktop apps and VS Code extensions stay as they are.
- These programs fill part of the context before your first question, Claude Code and Copilot CLI more than Pi. Zanmato warns you when a model's context is too small.
- Codex has no command-by-command approval: it runs commands in its own sandbox and asks when one has to leave it. The sandbox stops writing outside the project, not reading.
- Tested with Claude Code 2.1.352, Codex 0.179.0, Copilot CLI 1.0.128 and Pi 1.10.0. Later versions may change something: press **Test** after an update.

## Talk to your PC

<img src="docs/voice.png" alt="Voice control in Options: hold Right Ctrl, ready on an RTX 5060 Ti" width="280" align="right">

Open **Options → Voice control**. The first time, Zanmato offers to download a small voice model: [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF), about 1 GB, Apache 2.0 license, files checked after the download. It runs in its own llama.cpp, on the card with the most free memory or on the processor, separate from your chat model. Turn the voice off and that memory is free again.

- **Hold Right Ctrl.** Speak while you hold it, let go, and the words appear where the cursor is. If what you said is a command, Zanmato runs it instead. Pressing Right Ctrl together with another key, as in a normal shortcut, does not count.
- **Microphone always on, for commands.** No key to press. Zanmato listens and runs every command it hears; anything else you say is not typed. Commands that delete or send nothing (open, scroll, tabs, copy, back, volume) start as soon as they are recognized, checking every 0.3 seconds. The others (*press enter*, *paste*, *close window*, *type …*) wait for the end of the sentence. When you turn this mode on, Zanmato reminds you that anyone speaking near you, or a video, can give commands too.

Commands work in English and Italian: *open Notepad / YouTube / example dot com*, *scroll down (by three, a lot)*, *new tab*, *close tab*, *copy*, *paste*, *undo*, *save*, *go back*, *volume up*, *mute*, *press enter*, *new line*, *send*, *type …*. Dictation works in the languages the voice model knows (about 30).

The microphone opens only while you hold the key, or while the always-on mode is selected. Sound never leaves your PC. Windows does not let a normal program type into windows opened as administrator, so dictation does not reach them.

Measured on an RTX 5060 Ti with 12 Italian sentences spoken by the Windows voice: 11 understood, 56 to 196 ms to turn a sentence into text, about 2 GB of video memory. With the microphone always on, 10 commands out of 10 ran, and none of those that wait for the end of the sentence started early. Your voice and microphone will give different numbers: `prova/voce.ps1` measures them on your PC.

## Already using Ollama, LM Studio or Jan?

Keep them. Zanmato runs its own llama.cpp next to them and reuses the models they downloaded. It does not control those programs.

## Updates

**From the Microsoft Store:** from version 1.0.1, updates install by themselves when the model is off and the window is closed. If you turned off automatic updates in the Store, or your connection is metered, Zanmato only tells you. Version 1.0.0 does not do this: close it from the icon near the clock, then update it from the Store.

**From the setup:** Zanmato tells you when a new version is out. You can also let it install updates by itself, when the model is off and the window is closed, or tell it never to check. Before installing, it checks that the file is the one published here. After a successful update Zanmato tries to reload the model it was running. If an installation is interrupted, run the setup again.

## What goes over the internet

Local inference does not require an internet connection. External clients, plugins and tools may send data outside your PC. These are the main network connections.

| When | Where |
|---|---|
| You choose the NVIDIA engine in the setup | GitHub |
| Windows does not have WebView2, needed to draw the window | Microsoft |
| You search, expand a result or download files | Hugging Face receives the query, repository or requested file |
| You download the voice model | Hugging Face |
| Once a day, to know the latest version number (you can turn it off) | GitHub |
| You turn on web browsing for OpenCode, or for another connected agent | npm, then the sites the model opens |
| You enable documentation lookup in OpenCode, or in another connected agent | Context7 or your configured documentation service |
| From the next version: a model searches the web or reads a page from Claude Code, Codex, Copilot CLI or Pi. It asks you first, unless you choose otherwise | Exa, then the pages the model reads |

## How it is tested

Pushes to main and pull requests trigger [tests on GitHub](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml) on clean Windows Server 2022 and 2025 machines. Check the run result before relying on it. The suite is designed to install Zanmato, download a small model, turn it on, ask about text, a photo and a video, measure speed, remove the optional parts and uninstall. Another test runs the engine on a bare Windows without Visual C++, and another uses models downloaded with Ollama. Voice commands are checked on every push; the voice model itself is tested on a real card with `prova/voce.ps1`, because those machines have neither a card nor an Italian voice.

Those machines have no graphics card. On real cards, Zanmato has been tested with an RTX 3090 Ti and an RTX 5060 Ti, with both engines. **AMD and Intel cards are supported by the engine, but I have not tried them myself.** If you have one, [tell me how it goes](https://github.com/lupanostefano/zanmato/issues/new): it helps a lot.

## Build it yourself

You need Windows and [Inno Setup 6.7](https://jrsoftware.org/isdl.php). The compiler is already in Windows.

```powershell
git clone https://github.com/lupanostefano/zanmato
cd zanmato
.\compila.ps1          # makes Zanmato.exe
.\setup\prepara.ps1    # downloads the parts, checked by SHA-256
.\setup\crea.ps1       # makes the setup
```

The code is in C# (`src`), with the window in plain HTML, CSS and JavaScript (`ui`). Names and comments are in Italian.

## License

Copyright © 2026 Stefano Lupano. Zanmato is free software under the [GNU General Public License, version 3 only](LICENSE), without any warranty. You can use it, study it, change it and share it. If you distribute a modified version, its source code must be available under the same license.

The name Zanmato, the logo and the icon are not covered by that license: a modified version needs its own. [What you can do with them](TRADEMARK.md).

Additional permission under section 7 of the GPL: you may combine Zanmato with the Microsoft Edge WebView2 libraries and runtime and distribute the result. The other programs in the setup are separate and keep [their own licenses](THIRD-PARTY-NOTICES.md).

## Credits

Zanmato is made by [Stefano Lupano](https://github.com/lupanostefano). It stands on [llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org) and [Playwright MCP](https://github.com/microsoft/playwright-mcp): their licenses are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md). Voice control uses [Qwen3-ASR 0.6B](https://huggingface.co/ggml-org/Qwen3-ASR-0.6B-GGUF) by the Qwen team (Apache 2.0), downloaded only when you ask for it.

If Zanmato is useful to you, a star helps other people find it. You can also [buy me a coffee](https://ko-fi.com/hikari22).
