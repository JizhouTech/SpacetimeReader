# Third-Party Notices

SpacetimeReader (source-available edition) incorporates the third-party components listed below. **Each component remains under its own license and copyright.** The project's own original code is licensed under the **PolyForm Noncommercial License 1.0.0** (see [`LICENSE`](LICENSE)); that license does **not** apply to any third-party component. Anyone redistributing this project must comply with each component's license terms and retain the notices reproduced here.

---

## License note

**PolyForm Noncommercial 1.0.0 is source-available, not OSI-approved open source.** It permits noncommercial use, modification, and redistribution, but forbids commercial use. "Source-available edition" here means the source is published; it is not free/libre software in the OSI sense.

## Build dependencies (not redistributed)

This is a Unity project. Unity Engine and the Unity packages declared in [`Packages/manifest.json`](Packages/manifest.json) are required to build and run the project, but they are obtained separately through the Unity Editor / Unity Package Manager and are **not redistributed** in this repository:

- **Unity Engine and Unity modules / packages** (`com.unity.ugui`, `com.unity.burst`, `com.unity.ide.visualstudio`, `com.unity.multiplayer.center`, `com.unity.modules.*`) — proprietary, the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) / [Unity Terms of Service](https://unity.com/legal/terms-of-service).
- **Newtonsoft.Json** 3.2.1 (`com.unity.nuget.newtonsoft-json`) — © 2007 James Newton-King, MIT (SPDX: MIT; text in Appendix A).
- **SharpZipLib** 1.4.2 (`com.unity.sharp-zip-lib`) — © ICSharpCode SharpZipLib contributors, MIT (SPDX: MIT; text in Appendix A).

These packages are resolved by Unity into `Library/PackageCache` and are not stored in the repository.

---

## Components

### 1. FairyGUI
- **Version:** 5.2.0
- **Copyright:** © 2015 fairygui.com (ReadMe: © 2014–2025 FairyGUI.com).
- **License:** MIT (SPDX: MIT). Full text in Appendix A.
- **Upstream:** https://github.com/fairygui/FairyGUI-unity · https://www.fairygui.com/
- **Note:** The UI design project `SpacetimeReaderFGUI/` is authored with the free FairyGUI Editor; the published binary UI packages in `Assets/Resources/FGUI/` are project output, not third-party code.

### 2. HtmlAgilityPack
- **Version:** 1.12.4 (.NET Standard 2.0 assembly)
- **Copyright:** © zzzprojects.
- **License:** MIT (SPDX: MIT). Full text in Appendix A.
- **Upstream:** https://html-agility-pack.net/ · https://github.com/zzzprojects/html-agility-pack

### 3. juniversalchardet
- **Version:** 1.0.3
- **Copyright:** Mozilla-derived; © Mozilla Foundation / juniversalchardet contributors.
- **License:** Mozilla Public License 1.1 (MPL 1.1). See Appendix D.
- **Upstream:** https://github.com/mozilla/juniversalchardet

### 4. GlyphLoader
- **Version:** vendored source snapshot (78 `.cs` files).
- **Copyright:** © 2020–2025 WaterTrans and Contributors (per-file headers © 2020; bundled `LICENSE` © 2025).
- **License:** MIT (SPDX: MIT). Full text in Appendix A; bundled `LICENSE`.
- **Upstream:** https://github.com/watertrans/GlyphLoader
- **Modifications:** (1) WOFF2 / Brotli decompression support removed — the project only loads uncompressed TTF / OTF fonts; (2) the `System.Text.Encoding.CodePages` dependency removed — `Internal/NAME/NameEncoding.cs` resolves name-record encodings via `Encoding.GetEncoding` inside a `try/catch` that falls back to `Encoding.ASCII` when a code page is unavailable in Unity's .NET
  Standard 2.1 profile.

### 5. LibTessDotNet
- **Copyright:** © 2011 Silicon Graphics, Inc. (original GLU tessellator © Eric Veach, July 1994; libtess2 © Mikko Mononen; C# port LibTessDotNet).
- **License:** SGI Free Software License B 2.0 (Appendix B). The license header is retained in each source file.
- **Upstream:** libtess2 — https://github.com/memononen/libtess2 (C# port).
- **Modifications:** vertex / normal types use `UnityEngine.Vector3` (Unity port) so the tessellator output feeds Unity meshes directly.

### 6. BetterStreamingAssets
- **Copyright:** © .NET Foundation and Contributors (author Piotr Gwiazdowski / gwiazdorrr, dmprog.pl).
- **License:** MIT (SPDX: MIT). Full text in Appendix A; bundled `README.txt`.
- **Upstream:** https://github.com/gwiazdorrr/BetterStreamingAssets

### 7. Fonts

| Asset | Copyright | License | Location |
|---|---|---|---|
| **Source Han Sans CN Medium** (思源黑体) | © Adobe (Source Han Sans, Adobe + Google) | SIL Open Font License 1.1 (Appendix C) | `Assets/Resources/Fonts/SourceHanSansCN-Medium.otf`; `Assets/StreamingAssets/Fonts/SourceHanSansCN-Medium.otf` |
| **Alimama DongFangDaKai** (阿里妈妈东方大楷) | © 2023 阿里巴巴（中国）有限公司 / 淘宝（中国）软件有限公司 (Alibaba) | Alimama Font Legal Statement — free for commercial & noncommercial use; no standalone sale, no reverse-engineering, no removal of the legal statement (Appendix E) | `Assets/StreamingAssets/Fonts/Alimama_DongFangDaKai_Regular.ttf` |

---

## Project's own code (NOT third-party)

The following are original works of Shenzhen Jizhou Technology Co., Ltd. and are licensed under the PolyForm Noncommercial License 1.0.0 (see `LICENSE`): `Assets/Scripts/` (all `.cs` carry the copyright header)、`Assets/Plugins/Android/litu.aar`.

Built-in book texts (`Assets/Resources/Books/`) are public-domain works (《三国演义》 by Luo Guanzhong; *The Call of the Wild* by Jack London).

---

## Appendix — License texts

### A. MIT License
Applies to: FairyGUI, HtmlAgilityPack, GlyphLoader, BetterStreamingAssets (and, as build-time dependencies, Newtonsoft.Json and SharpZipLib). Each component's copyright notice above applies; the permission notice is reproduced verbatim:

```
The MIT License (MIT)

Permission is hereby granted, free of charge, to any person obtaining a copy of
this software and associated documentation files (the "Software"), to deal in
the Software without restriction, including without limitation the rights to
use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of
the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS
FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR
COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER
IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN
CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
```

### B. SGI Free Software License B 2.0 (LibTessDotNet)
```
SGI FREE SOFTWARE LICENSE B (Version 2.0, Sept. 18, 2008)
Copyright (C) 2011 Silicon Graphics, Inc.
All Rights Reserved.

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies
of the Software, and to permit persons to whom the Software is furnished to do so,
subject to the following conditions:

The above copyright notice including the dates of first publication and either this
permission notice or a reference to http://oss.sgi.com/projects/FreeB/ shall be
included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED,
INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A
PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL SILICON GRAPHICS, INC.
BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT,
TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE
OR OTHER DEALINGS IN THE SOFTWARE.

Except as contained in this notice, the name of Silicon Graphics, Inc. shall not
be used in advertising or otherwise to promote the sale, use or other dealings in
this Software without prior written authorization from Silicon Graphics, Inc.
```
Original Author: Eric Veach, July 1994. libtess2: Mikko Mononen.

### C. SIL Open Font License 1.1 (Source Han Sans CN)
Full license text is available at https://scripts.sil.org/OFL. The OFL permits use, study, modification, and redistribution of the font software (including bundling with software), provided the font is not sold by itself, reserved font names are respected, and the license/copyright notice is retained. Source Han Sans is © Adobe.

### D. Mozilla Public License 1.1 (juniversalchardet)
juniversalchardet 1.0.3 is licensed under the **Mozilla Public License 1.1 (MPL 1.1)**: https://www.mozilla.org/en-US/MPL/1.1/.

### E. Alimama Font Legal Statement (Alimama DongFangDaKai)
© 2023 阿里巴巴（中国）有限公司 / 淘宝（中国）软件有限公司. Alimama grants a free, ordinary license to download, install, and use the font for lawful commercial or noncommercial purposes. Unless explicitly authorized, you may **not**: (1) copy, convert, translate, decompile, reverse-engineer, split, crack, or otherwise attempt to derive source code from the font software; (2) delete, overwrite, or modify any part of the font's legal statement; (3) sell, rent, lend, transfer, sublicense, or otherwise dispose of the font standalone for a price; (4) publish false information implying a commercial partnership, sponsorship, or endorsement by Alimama or its affiliates. Official source: https://www.iconfont.cn/fonts (Alimama DongFangDaKai detail page).
