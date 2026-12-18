# Third-party notices

Zanmato itself is released under the GNU General Public License, version 3 only (see `LICENSE`). Its source code is at
<https://github.com/lupanostefano/zanmato>. Additional permission under section 7 of the GPL: you may combine Zanmato with
the Microsoft Edge WebView2 libraries and runtime and distribute the result.
Its setup also contains, or downloads, the programs below.
Each one keeps its own license. None of them has been modified.

| Component | Version | License | How you get it |
|---|---|---|---|
| [llama.cpp](https://github.com/ggml-org/llama.cpp) (Vulkan build) | b12977 | MIT | inside the setup |
| [LLVM OpenMP runtime](https://openmp.llvm.org/) (`libomp.dll`, part of llama.cpp builds) | - | Apache 2.0 with LLVM exceptions | inside the setup |
| [llama.cpp](https://github.com/ggml-org/llama.cpp) (CUDA build) | b12977 | MIT | downloaded by the setup if you choose the NVIDIA engine; included in the Microsoft Store version |
| NVIDIA CUDA runtime libraries (`cudart`, `cublas`) | 13.5 | [NVIDIA CUDA EULA](https://docs.nvidia.com/cuda/eula/index.html) | downloaded from the llama.cpp release page if you choose the NVIDIA engine; included in the Microsoft Store version |
| [FFmpeg](https://ffmpeg.org/) shared libraries, `ffmpeg.exe`, `ffprobe.exe` | 9.1 (`b19b76de55`) | LGPL 2.1 or later / LGPL 3 | inside the setup, optional |
| [Node.js](https://nodejs.org/) with npm | 26.15.1 | MIT and others, see `node\LICENSE` | inside the setup, optional |
| [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/) SDK libraries | see `lib` | Microsoft, BSD-style | inside the setup |
| Microsoft Edge WebView2 Runtime | current | Microsoft | installed by Microsoft's own installer, only if it is missing |
| Microsoft Visual C++ runtime (`msvcp140.dll`, `vcruntime140*.dll`) | 14 | Microsoft Visual Studio redistributable terms | inside the setup |
| [Playwright MCP](https://github.com/microsoft/playwright-mcp) | 0.0.80 | Apache 2.0 | downloaded from npm only when you turn on "Use the browser" |

Models are not part of Zanmato. The ones Zanmato suggests, and the voice model, come from Hugging Face under Apache 2.0. Models you find with the search have the license their authors chose: Zanmato shows it before the download.

## FFmpeg source code

The FFmpeg files come unchanged from the LGPL shared build
[`autobuild-2026-11-30-12-45`](https://github.com/BtbN/FFmpeg-Builds/releases/tag/autobuild-2026-11-30-12-45) by BtbN.

- Source code: <https://github.com/FFmpeg/FFmpeg/tree/b19b76de55>
- Build scripts and the libraries it includes: <https://github.com/BtbN/FFmpeg-Builds>

Zanmato runs FFmpeg as a separate program. You can replace the files in the `ffmpeg` folder with your own build.
The license text is in `ffmpeg\LICENSE.txt`.

## llama.cpp license

```
MIT License

Copyright (c) 2023-2026 The ggml authors

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```
