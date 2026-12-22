# Changelog

## 1.3.0

A new face, its own web reader, and less friction: the same Zanmato, redrawn from the first window to the last.

### The look

- **Redrawn from top to bottom.** Panels, chat, windows, wordmark and icons. Every model has its own light, two colours and a shape born from its name, and it follows what the model is doing. The icon near the clock shows whether Zanmato is off, loading, on or ready.
- **Full screen.** Pocket-sized in a corner or filling the screen, with conversations and projects on the left, the chat in the middle and the panel on the right. F11 switches between the two.
- **It greets you by name.** It asks on the first start, and every conversation knows. The name stays on your PC, and you can skip it, change it or remove it.
- **A gentle first tour** inside the chat, one thing at a time. You can skip it, and take it again from Options.
- **Clearer panels.** Each one opens with a sentence that says how things are. The underlined words are what you can change.

### Apps

- **Watch them take shape.** While the model writes an app, thousands of lights move with the code. The animation changes every time.
- **Small models can write working apps.** Zanmato gives them a simpler job, tries the page with its buttons in an isolated view, and asks again up to four times if something does not respond. Check the sums and the texts yourself.
- **Forms and saved data** now work in the preview. Saved data disappears when you close it, and nothing is sent anywhere.
- **A new preview.** Phone, tablet and full-width sizes, a Restart button and a divider you can drag.

### Internet and permissions

- **SilverFly**, Zanmato's own page reader. It opens pages straight from your PC, with no service in between and no cookies, never runs the page's program, ignores text the page hides from people, and refuses addresses on your home or office network. Search uses Wikipedia. Exa, which searches the whole web but may use the words to train its models, is off until you turn it on in Options.
- **Automatic mode**, off until you turn it on, for the whole app or for one project. The model carries on without asking at every step. It still stops before closing, deleting, sending, paying or saving inside an app, before reading outside the folder, and when something it read may be trying to trick it.
- **Websites can no longer talk to your model.** Pages open in your browser are refused. Programs on the PC, such as those in the Harness tab, work as before.
- **Security review.** Stricter checks on files, links, network addresses and everything the model reads. The [technical sheet](docs/TECHNICAL-SHEET.md) lists the attacks, the results and what is still open.

### Projects and conversations

- **Folders and a tree on the left.** Resize the list, rename, pin and move conversations and projects.
- **Short names.** Conversations are named after what they are about, not your whole first question. A name you choose is never changed.
- **Rules without a blank page.** Answer a few short questions and the model turns them into short lines for you to check. A new conversation in a project knows what the last four were about.
- **Line by line.** Every changed file shows how many lines were added and removed. Click for the full comparison, and copy it as a diff.

### Models

- **The model next to Send.** The list shows every model on your PC, how big it is and whether it sees images. One click loads it.
- **The live Hugging Face catalog** is on the Models page, under the models you already have. It updates every half hour while you look at it.
- **Images with any model.** If the file that lets a model see is already on this PC, one click connects it. Otherwise Zanmato offers a small second model that looks in its place.
- **Draft tokens (MTP)** are always visible in Tweak, and work with models that keep that part in a separate file.
- **Store updates** show their progress.

## 1.2.0

The chat becomes a place to work: files, projects, apps and your PC, with a switch for each permission.

### Files and projects

- **Files in the chat.** Choose a folder and the model can read, search, create, edit, move and bin files there. Three levels: read and change, ask before every change, or read only. The Recycle Bin and scripts always ask, with No already selected. Outside the folder the model can only read, if you allow it; private places such as passwords and keys stay closed.
- **Undo.** Every change shows what changed and has an Undo button. Copies are kept for 30 days. If you say no to a change, the answer always says that nothing was done.
- **Longer jobs.** Up to 150 operations per request. When the model's memory fills up, the oldest results make room, and the model can ask for them again. It stops by itself when its last operations change nothing, and tells you what it did and what is left.
- **Search and long files.** Long files are read in pieces. Search looks inside subfolders and says what it left out or could not read, for example when OneDrive is not running.
- **Projects.** A folder and its conversations, together, as a tree beside the chat. Rules and memory live in an AGENTS.md file that every conversation of the project reads. Say “remember that…” and Zanmato writes it there; you can undo it. Removing a project from the list leaves its files and conversations in place.
- **Instructions.** Write once how you want to be answered. Zanmato also finds the permanent instruction files of your projects and programs, explains them, counts their tokens and lets you edit them.

### Apps and programs

- **Apps, beside the chat.** Ask for an app and the model writes it as one HTML page, which opens next to the chat, ready to use. It runs isolated, without internet and without your files. Other pages open with JavaScript off until you turn it on. Nothing opens by itself after the model has read from the internet or from another app.
- **Tested before “done”.** Zanmato opens the page in a hidden, isolated test first. If its program breaks, the model sees the error and its line, and can fix it. The test does not run once text from the internet has entered the chat.
- **Run programs**, off until you turn it on. The model can run the JavaScript programs in your folder to see whether they work: in a copy of your files, closed in a Windows container, without internet. It shows the file and asks every time, or never again for a folder if you choose Always. Node.js is included.

### Your PC and the internet

- **Use the PC**, off until you turn it on. Write "open Spotify", "volume up" or "move the window to the left" and Zanmato does it, even with the model off or without a graphics card. It asks before closing anything.
- **The model can use an app for you.** It reads the window, clicks, types, scrolls and tells you what changed. It asks before each new app, and every time before it deletes, sends, pays, saves or closes. It never touches passwords, and it does not use browsers, terminals, password managers, Windows settings or remote desktops. When an app does not describe itself, a model that sees images can look at a picture of the window.
- **Internet**, off until you turn it on. Before every search you see the exact words and answer yes or no. After a search, the model has to ask before every change to your files.

### The chat

- **Seven switches.** Files, Think, Images, Internet, Use the PC, Run programs and Instructions. Each one says what it allows, what it costs in memory and whether anything leaves your PC.
- **Images and videos for every model.** If yours cannot see, another model on your PC looks and tells it what is there, and you can read what it saw. Videos are read as a few frames, without sound.
- **Reasoning levels.** If the model has its own levels, such as Low, High and Very high, you pick one from the Think button. Zanmato remembers the choice for each model.
- **Quieter thinking.** The model's reasoning stays closed until you open it, and its work inside an app takes up one line. A small ring of light turns while it thinks, with a shape that comes from the model's name.

### Models

- **A new search.** The Hugging Face page opens on Trending, New, Most downloaded, Most liked and Updated, with categories for chat, images, code, reasoning, speech, embedding and reranking. Each model shows its real size, its date and whether it suits your PC, and Zanmato marks the best version.
- **More models.** Those split into several files, or kept in subfolders, can now be found and downloaded.
- **Draft tokens (MTP) in Tweak.** Models that include them can turn them on, and choose how many.
- **llama.cpp v1.2.0** (b13368).

### Voice

- **Many more commands** in English and Italian, for Windows, apps, tabs, media and the mouse. A small classifier, running on your PC, decides the sentences the rules do not know. After that, the model that is already on can help, if it passes a short test first.

### Look and feel

- **Wide window** with the conversations on the left, fonts with a live preview, text size, and three new themes: High contrast, Graphite and Sepia.
- **Simple or Complete.** Choose at first start how much to see. Nothing is removed, and you can change your mind at any time.
- **Questions, warnings and folder choice** now happen in Zanmato's own windows. The button says exactly what will happen, and Cancel is already selected.
- **Updates.** A version that has just come out can take some hours to reach the app: Zanmato now says so and offers the Store page. In Options, the update button no longer covers the text.

### Good to know

- Small models make mistakes more often, above all with images, when using apps and when creating new ones.
- The words you approve for a search go to Exa, which may also use them to train its models. The rest of the chat stays on your PC.
- A program under test can see your Windows user name and the PC name. It has no internet, so they stay on your PC.
- From this version Zanmato has its own terms of use, one page in English and Italian, inside the program. It stays free, and it comes only from the Microsoft Store. Versions up to 1.1.0 stay under the GPLv3.

## 1.1.0

- Chat: a tab beside the panel opens a chat with the model you chose, with the values you set in Tweak. If llama.cpp is off, writing turns it on.
- Context counter: how many tokens the conversation uses, counted by the model itself, and what fills them. When it gets full you can summarise, and go back.
- Attachments: text and code, PDF, Word, Excel, PowerPoint, OpenDocument, RTF and images. You see how many tokens each one takes before sending. Scanned PDFs have no text to read.
- Change a value in Tweak and the chat offers to answer again with the same question and the same seed, side by side, with the real speed difference. One click puts the old values back.
- If llama.cpp stops halfway, the text stays and the answer can continue from there.
- Formulas, tables and code are drawn as they should be, with syntax colours. A page written in HTML opens in your browser, next to the previous answer when you are comparing; its JavaScript stays off until you turn it on. Dictate by holding the microphone button.
- Conversations are saved only on your PC, and you can delete them one by one.
- Light theme: in Options choose Light, Dark or System, which follows Windows even while it changes. It covers the panel, the chat, the tour, the previews, the menu and the icon by the clock.
- License: still GPLv3, with one added term. Modified versions must say "Based on Zanmato by Stefano Lupano".

## 1.0.1

- Harness: besides OpenCode, Zanmato finds Claude Code, Codex, GitHub Copilot CLI and Pi, and connects them to your local models. Your own configuration of those programs stays as it is.
- A model asks you before it searches the web or opens a page from those four programs. You can change it.
- Finds OpenCode 2.6 and later. Its program changed name, so the Harness tab did not appear.
- Microsoft Store version: updates install by themselves when llama.cpp is off and the window is closed. Before, Windows waited for Zanmato to be closed.

## 1.0.0

First public version.

- One switch turns llama.cpp on and off and gives the graphics memory back.
- Setup with everything inside: llama.cpp for NVIDIA, AMD and Intel cards, plus optional parts (faster NVIDIA engine, ffmpeg for videos, Node.js for web browsing).
- Finds the models you already downloaded with Ollama, LM Studio, Jan or Hugging Face and uses them where they are.
- Offers models that fit your card, with files checked after the download.
- Tweak: change context, memory and speed settings with plain explanations, see the memory they need before loading, then measure. A big number says how much faster or slower the model writes, comparing only real measurements made the same way on the same card.
- Harness: connects OpenCode to your local models and lets you choose what each one may do.
- Updates: it tells you, installs them by itself, or never checks. You choose.
- Voice: hold Right Ctrl to dictate or give commands, or keep the microphone always on to give any command. Runs on your card with a local voice model.
- Guided tour the first time you open it: the real panel goes dark except for the part being explained, with the data of your own PC. It shows up once, and you can take it again from Options.
- English and Italian.
- Free software under the GPLv3. The name and the logo are reserved.
