# SpacetimeReader

English | [中文](README.zh.md)

---

## The "Story" Part

This part isn't so formal. Here's the story: on April 8, 2025, I wrote a piece of software, just for fun. There's nothing special about it — it's just a reading app that a guy with a mechanical engineering background cobbled together using a game engine. But after using it for a little over two months, I noticed my vision had improved, and that's when I started taking it seriously. From then to today, I've used my own software for more than 20 months. My myopia dropped from -6.00D to -5.00D, and the axial length of both eyes shortened by nearly 0.19 mm.

The examination records are in [VisionTracking.pdf](VisionTracking.pdf). The time span is long, and I moved once in between, so the measurements weren't taken in one fixed place — strictly speaking, this doesn't follow the controlled-variable principles of scientific research. In the end, this whole project is just my own account, and how much you trust it is up to you.

The interface looks like this. Text moves character by character from the near plane to the far plane, and the direction of movement shifts slowly over time. The edges and the fill of the text use two high-contrast colors to stand out from the background. The wireframe is there to better "trick the brain," helping form stereoscopic vision so both eyes can "gaze into the distance" comfortably while reading.

<img src="./SpacetimeReaderFGUI/assets/MainUI/images/InterfaceChinese.jpg" width="500" alt="Software interface">

**How to read while "gazing into the distance"**: Place the screen at a comfortable distance (30–50 cm), pick a lamp or a window behind you as a reference, and treat the screen like a mirror to look at that reference. Your focal point then lands behind the screen. Hold that state while looking at the text on the screen, and you'll see the text moving in 3D space, as shown below. Once you get the hang of it, you can shift your focus behind the screen without any reference.

<img src="./SpacetimeReaderFGUI/assets/MainUI/images/EnglishDiagram.jpg" width="600" alt="">

**About effectiveness**: This method hasn't been clinically validated. So far it has only worked for me, and the recovery is very slow. If I can only bring my prescription down by 0.50D every 10 months, it would still take me 100 months — and I'm not sure I'll ever get to take off my glasses. If you have any eye condition, please seek professional treatment at a hospital. If you feel visual fatigue, dizziness, or any other discomfort while using this software, stop immediately.

**About the principle**: I can only offer the simplest inference. The eyes have a capacity for self-healing: as long as you stay in a state of gazing into the distance for a long time — whether truly looking into the distance, or actively pushing your focus behind the screen — the circulatory system inside the eyeball slowly drains its contents (the vitreous body is 98% water), which shortens the axial length. There's no rigorous proof here — just a principle that feels intuitively self-evident, with an intuitive universality to it. If you have the right conditions, I think gazing into the distance outdoors is an even better choice. But if you read on your phone for long stretches, you can use this software the way I do: pull your focus farther back, tune out most of your field of view, and concentrate on one small area. That way, even with a screen right in front of your eyes, nothing stops your gaze from projecting out to infinity — where there's another world, another spacetime, and maybe infinite possibilities.

**About usage duration**: Most of the time I stuck to at least 30 minutes a day, 5–6 hours a week, with a proper break after every 30 minutes of reading. In practice it fluctuated: when I was busy, I'd go days or even a month without using it; when I had free time, I sometimes used it for more than 8 hours in a day. I never used it just for the sake of using it — I read books I was genuinely into, like *Journey to the West*, *Dream of the Red Chamber*, *The Odyssey*, *The Three Musketeers*, and other popular novels.

**About auxiliary measures**: I didn't use any auxiliary measures. I simply read while following the moving text and gazing into the distance. No medication, no surgery, no acupuncture or massage, no rapid eye-rolling or any kind of grimacing, no complex physical or chemical interventions, and no blurring method — all the text stays clear in my field of view. Some of the measures above, like medication and massage, are probably effective, but I don't have the professional ophthalmological knowledge to apply them. Others, like eye-rolling or grimacing, I believe only cause a brief elastic deformation of the eyeball — a short-term, partial improvement in vision that doesn't last; worse still, I've heard of people who reportedly suffered retinal detachment from eye-rolling.

**About reading distance**: When your focus lands behind the screen, holding your eyes too close to the screen causes double vision, making it hard to form comfortable binocular stereoscopic vision. After all, what your eyes see isn't a real 3D scene. But the farther the distance, the closer it gets to gazing at distant scenery in real life. On a phone, 30 cm is enough for reading; if the screen is larger, like on a tablet, you should increase the distance.

**About eyeglass prescription**: Wear glasses with both sphere and cylinder fully corrected, or with the sphere undercorrected by 0.50D and the cylinder fully corrected. There's no need to drastically cut your prescription, since that would affect your daily life — only switch to lower-prescription glasses once you notice a clear improvement in your vision. Note that the cylinder (astigmatism) should be fully corrected; otherwise the text may appear to shake while reading.

**About the nature of this software**: Iodized salt can improve goiter, but it's still a condiment. Even if this software is eventually proven to work universally (which, at present, carries considerable uncertainty), it's still just a reading app — and people who don't enjoy reading won't use it for long anyway. The method of focusing your line of sight behind the screen can be applied to any software, not just this one. In fact, I really like using this method when watching extreme sports videos — it lets me feel the visual experience of the athletes more vividly.

## The "Formal" Part

## Overview

SpacetimeReader reimagines e-book reading as an immersive 3D experience: text moves in stereoscopic space, giving the eyes something deeper to focus on than a flat screen. The goal is to ease the eye strain that comes from prolonged screen reading.

## Features

- **Stereoscopic reading**: Place the screen 30–50 cm from your eyes and actively focus your line of sight behind the screen to form stereoscopic vision.

- **Reading configuration**: Font size / characters per line / line count, line width, movement speed, movement interval, movement distance, hidden text, and more — all with real-time preview.

- **Book sources**: 2 built-in books (Chinese *Romance of the Three Kingdoms*, English *The Call of the Wild*), plus import local TXT / EPUB files yourself.

  `Usage tip: swipe left/right on empty space to turn pages, long-press to pause the text movement, and tap on text to open the quick menu.`

## Tech Stack & Dependencies

| Category | Component | License |
|---|---|---|
| Engine | Unity 6000.2.7f2 (Unity 6.2) | Unity proprietary license |
| UI framework | FairyGUI 5.2.0 + FairyGUI Editor | MIT |
| Glyph loading | GlyphLoader | MIT |
| Mesh tessellation | LibTessDotNet | SGI Free Software License B 2.0 |
| StreamingAssets access | BetterStreamingAssets | MIT |
| JSON | Newtonsoft.Json 3.2.1 | MIT |
| Compression | SharpZipLib 1.4.2 | MIT |
| HTML parsing | HtmlAgilityPack 1.12.4 | MIT |
| Charset detection | juniversalchardet 1.0.3 | MPL 1.1 |
| Fonts | Source Han Sans CN, Alimama DongFangDaKai | OFL 1.1 / Alimama free commercial license |

See [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md) for the full copyright and license list.

## Requirements

- **Unity 6000.2.7f2** (installed via Unity Hub), with **Android Build Support** (including SDK / NDK / OpenJDK) enabled.
- **FairyGUI Editor** (free, for editing / publishing the UI design project): https://www.fairygui.com/
- **No paid Asset Store assets required**: the 3D text engine (GlyphText) is built on open-source sub-libraries (GlyphLoader / LibTessDotNet / BetterStreamingAssets); clone it and it builds and runs out of the box.
- Target platform: Android (device or emulator); can also run and debug directly in the Unity Editor.

## Getting Started

1. **Clone the repository** and open the project root (`SpacetimeReader/`, the directory containing `Assets/`, `Packages/`, `ProjectSettings/`) with Unity Hub using **6000.2.7f2**.
2. On first open, wait for Unity to finish importing assets and compiling scripts (including the open-source sub-libraries under `Assets/3rdParty/`).
3. **UI design project** (only if you need to modify the UI): open `SpacetimeReaderFGUI/SpacetimeReaderFGUI.fairy` with FairyGUI Editor and publish to `Assets/Resources/FGUI/` (generates `MainUI_fui.bytes` and atlases). You don't need to republish just to run the app.
4. **Run / Build**:
   - Editor: open `Assets/Scenes/MainScene.unity` and enter Play mode to debug.
   - Android: `File → Build Settings → Android → Switch Platform → Build`, then install to a device.

## Directory Structure (Assets top level)

```
Assets/
├─ Scripts/            Project's own code (Base / FGUI / Function / Utils + root, including the 3D text engine), all with copyright headers
├─ FairyGUI/           FairyGUI runtime and editor scripts (MIT)
├─ 3rdParty/           Open-source sub-libraries: GlyphLoader (MIT) / LibTessDotNet (SGI) / BetterStreamingAssets (MIT)
├─ Plugins/            Android templates / litu.aar (own AndroidBridge) / HtmlAgilityPack.dll / juniversalchardet.jar
├─ Resources/          Books / BookCovers / FGUI (binary+Lang) / Fonts / Agreements / Background / Logo / Material
├─ StreamingAssets/    Fonts (Source Han Sans CN, Alimama DongFangDaKai)
├─ Prefabs/ Scenes/ Shaders/ Texture/
SpacetimeReaderFGUI/   FairyGUI UI design project (.fairy)
```

## License

This project's **own code** is licensed under the **PolyForm Noncommercial License 1.0.0** (full text in [`LICENSE`](LICENSE)):

- ✅ Allowed: use, modification, and redistribution for noncommercial purposes such as personal study, research, experimentation, and hobby projects.
- ❌ Prohibited: any commercial use. Commercial licensing requires separate permission from the copyright holder.

**Third-party components are not covered by this license**; each follows its own license — see [`THIRD_PARTY_NOTICES.md`](THIRD_PARTY_NOTICES.md).

## Disclaimer

**This software is an e-book reading application provided for study, exchange, and technical research only. When using this software, please keep your eyes at least 30 cm from the screen and take an appropriate break after every 30 minutes of reading. If you experience visual fatigue, dizziness, or other discomfort, please stop using it immediately.**

**The stereoscopic mode offered by this software is an auxiliary reading-experience feature with no clinical validation, and it is not a substitute for professional eye treatment.**

**This software is intended for adult users. If you are under 18 years of age, you may only use this software upon the explicit consent of your legal guardian.**

This software is provided "as is", without any express or implied warranty. To the maximum extent permitted by law, the copyright holder shall not be liable for any damages arising from use of this software or the terms of this license. By using this software, you agree to all terms in [`LICENSE`](LICENSE).

---

Required Notice: Copyright (C) 2025-2026 Shenzhen Jizhou Technology Co., Ltd. All rights reserved.
