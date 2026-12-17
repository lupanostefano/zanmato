<div align="center">

<img src="grafica/testa.jpg" alt="Zanmato: local AI on your own graphics card. One switch: on, off." width="900">

<br><br>

[![Download for Windows](https://img.shields.io/badge/Download_for_Windows-f5f1e7?style=for-the-badge&logoColor=0b0d0e)](https://github.com/lupanostefano/zanmato/releases/latest)

[![CI](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml/badge.svg)](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml)
![Windows 10 and 11](https://img.shields.io/badge/Windows-10_and_11-1b1f20)
![NVIDIA, AMD, Intel](https://img.shields.io/badge/cards-NVIDIA%2C_AMD%2C_Intel-1b1f20)
[![GPLv3 license](https://img.shields.io/badge/license-GPLv3-1b1f20)](LICENSE)

**Run AI models on your own PC without learning how.**<br>
Install Zanmato, pick a model, press ON. Your questions, files and photos stay on your computer.

</div>

<br>

<table>
<tr>
<td width="33%"><img src="docs/on.png" alt="Summary: the model is on, with the memory used on each card"></td>
<td width="33%"><img src="docs/models.png" alt="Models: your own files and models that suit your card"></td>
<td width="33%"><img src="docs/tweak.png" alt="Tweak: settings with plain explanations and a memory estimate"></td>
</tr>
<tr>
<td align="center"><b>One switch</b><br>What is running, and how much memory it takes</td>
<td align="center"><b>Your models</b><br>The ones you have, and ones that fit your card</td>
<td align="center"><b>Tweak</b><br>Every setting explained, with its real cost</td>
</tr>
</table>

## Why you will like it

**Your graphics card is yours again.** A local model keeps many gigabytes of video memory even when you are not using it. Press OFF before a game or a render and the memory is free. Press ON and it comes back.

**No command line.** [llama.cpp](https://github.com/ggml-org/llama.cpp) is one of the best engines for local AI, but it is made of commands and options. Zanmato brings it along, already set up, and puts it behind a switch.

**You see what is going on.** How much memory the model takes on each card, how much other programs take, how fast it is writing, and what went wrong in plain words when something does.

**No second copy of your models.** Zanmato finds what you already downloaded with Ollama, LM Studio, Jan or Hugging Face and uses the files where they are.

**It tells you before it breaks.** Change a setting and you see how many gigabytes the model will need, before loading it. Then measure the real speed with one button.

**Works with your other programs.** Anything that speaks the OpenAI API can use your local model, and [OpenCode](https://opencode.ai) connects with one click.

**Free, private, no account.** No ads, no subscription, no data collection. The code is here.

## Install

1. Download `Zanmato-Setup` from the [latest release](https://github.com/lupanostefano/zanmato/releases/latest) and open it. No administrator password needed.
2. Choose what to add. The setup explains each part, and you can change your mind by opening it again.
3. Open Zanmato, pick a model, press ON.

| Optional part | What it is for | Without it |
|---|---|---|
| **Faster NVIDIA engine** (660 MB download) | The fastest choice for GeForce GTX 16, RTX 20, 30, 40, 50 and later | The engine already included works with NVIDIA, AMD and Intel |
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

All of them can see images and have a free license (Apache 2.0). You can use any other GGUF model too. Without a graphics card Zanmato runs on the processor: it works, only slower.

## Use it from your other programs

When it is ON, Zanmato answers at this address, only from your PC:

```text
http://127.0.0.1:8080/v1
```

It is the same format as OpenAI's, so most AI programs accept it. If port 8080 is already taken, Zanmato picks another one: you find it, with a button to copy it, under Options.

**OpenCode.** The Harness tab connects it to your models and lets you decide, with switches, what each model may do: see images, watch videos, browse the web, change files, run commands. Each switch says what it does and what to watch out for.

## Already using Ollama, LM Studio or Jan?

Keep them. Zanmato runs its own llama.cpp next to them and reuses the models they downloaded. It does not control those programs.

## Updates

Zanmato tells you when a new version is out. You can also let it install updates by itself, when the model is off and the window is closed, or tell it never to check. Before installing, it checks that the file is the one published here. After the update your model comes back as it was.

## What goes over the internet

Your conversations never do, unless you give a model web tools. Zanmato connects only for these reasons:

| When | Where |
|---|---|
| You choose the NVIDIA engine in the setup | GitHub |
| Windows does not have WebView2, needed to draw the window | Microsoft |
| You download a model | Hugging Face |
| Once a day, to know the latest version number (you can turn it off) | GitHub |
| You turn on web browsing for OpenCode | npm, then the sites the model opens |

## How it is tested

Every change is [tested by GitHub](https://github.com/lupanostefano/zanmato/actions/workflows/ci.yml) on clean Windows Server 2022 and 2025 machines. The test installs Zanmato, downloads a small model, turns it on, asks about a text, a photo and a video, measures the speed, removes the optional parts and uninstalls. Another test runs the engine on a bare Windows without Visual C++, and another uses models downloaded with Ollama.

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

## Credits

Zanmato is made by [Stefano Lupano](https://github.com/lupanostefano), under the [GPLv3 license](LICENSE). It stands on [llama.cpp](https://github.com/ggml-org/llama.cpp), [FFmpeg](https://ffmpeg.org), [Node.js](https://nodejs.org) and [Playwright MCP](https://github.com/microsoft/playwright-mcp): their licenses are in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

If Zanmato is useful to you, a star helps other people find it. You can also [buy me a coffee](https://ko-fi.com/hikari22).
