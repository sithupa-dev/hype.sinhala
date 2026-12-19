<p align="center">
  <img src="assets/mark.png" width="80" alt="hype.sinhala app icon">
</p>

<h1 align="center">hype.sinhala</h1>

<p align="center">
  <strong>Offline Sinhala keyboard for Windows</strong> &nbsp; · &nbsp; Phonetic &nbsp; · &nbsp; Wijesekara &nbsp; · &nbsp; Unicode ↔ FM
</p>

<p align="center">
  ඉංග්‍රීසි යතුරුපුවරුවෙන් <strong>sixhala</strong> ලියන්න. සිංහල අකුරු එතැනම පෙනෙයි.
</p>

![The offline Sinhala editor showing a greeting and two sentences](docs/keyboard.png)

## Start typing

Download **hype.sinhala-v1.1.0-Windows.zip** from **Releases → Assets**, extract the ZIP and open **hype.sinhala.exe**. Use Windows 10 or 11 with .NET Framework 4.8 or later. This portable build is unsigned.

1. Set the Windows keyboard to **ENG** and turn Caps Lock off. The app starts in **Phonetic** on the **Unicode font** tab.
2. Press `s`, `i`, then `x`. Watch **ස් → සි → සිං** appear at the cursor. Finish with `hala` to get **සිංහල**.
3. Choose **Copy text** to paste ordinary Sinhala into a message or document. Use **Convert** only when you want the other encoding.

**සිංහලෙන් ලියන්න** — Windows keyboard එක ENG තියාගන්න. බින්දුව (ං) ලියන්න කුඩා `x` ඔබන්න. ලොකු අකුරක් අවශ්‍ය නම් Shift එක්ක අදාළ යතුර ඔබන්න. ඉංග්‍රීසි වචනයක් ලියන්න **English** තෝරන්න. ආපහු සිංහලෙන් ලියන්න **Phonetic** තෝරන්න. සියලුම මූලික අකුරු සඳහා **F1** ඔබන්න.

## Phonetic keys

The keys are case-sensitive. Each press edits the current syllable. In version 1.1.0 spelling is literal, so `sinhala` gives සින්හල and `sixhala` gives සිංහල.

| Type | Result | Type | Result |
| --- | --- | --- | --- |
| `x` / `X` / `H` | ං / ඞ / ඃ | `a aa A Aa` | අ ආ ඇ ඈ |
| `k ka kaa kA kAa` | ක් ක කා කැ කෑ | `ki kii ku kuu` | කි කී කු කූ |
| `ke kee kai` | කෙ කේ කෛ | `ko koo kau` | කො කෝ කෞ |
| `ta tha thha` | ට ත ථ | `da dha dhha` | ඩ ද ධ |
| `sha Sa sa` | ශ ෂ ස | `na Na la La` | න ණ ල ළ |
| `zga zda zdha Ba` | ඟ ඬ ඳ ඹ | `kra kya kR` | ක්‍ර ක්‍ය කෘ |
| `aayuboowan` | ආයුබෝවන් | `shrii laxkaa` | ශ්‍රී ලංකා |
| `mama sixhala liyanawaa` | මම සිංහල ලියනවා | `puLuwan` | පුළුවන් |

Already have text in English letters? **Paste as keys** interprets copied text as phonetic keystrokes. Wrap English words in `[[double brackets]]` to keep them in English during this operation. A normal paste keeps everything as written. For Wijesekara input, try typing `isxy,` for සිංහල.

<details>
<summary>See the keyboard guide and the empty editor</summary>

![The built-in scrollable key guide](docs/guide.png)
![The editor ready for the first keystroke](docs/empty.png)

</details>

## Work with an FM document

| Goal | Steps |
| --- | --- |
| Copy normal Sinhala | Type or paste in **Unicode font**. Choose **Copy text**. |
| Create FM text | Choose **Convert**. The app opens **Legacy font** and copies the result. Paste into your document and apply FM Abhaya or a compatible font. |
| Recover Unicode from old FM text | Select **Legacy font**. Paste FM codes. Choose **To Unicode** to view and copy Sinhala. |
| Inspect or edit either version | Select **Split view**. Click in a pane to edit it. Use the font tabs to switch without copying. |
| Work with files | Choose the format first, then **Open .txt** or drop one plain-text file into the window. **Save .txt** writes the selected format as UTF-8. |

![Unicode and FM text shown side by side](docs/converter.png)

Both panes can look alike when an FM font is installed. Select **&lt;/&gt;** to inspect the codes. Without an installed FM font, the app displays those codes automatically. For instance, සිංහල becomes `isxy,` and ආයුබෝවන් becomes `wdhqfndajka`.

<details>
<summary>See the raw FM codes and dark theme</summary>

![Raw FM codes paired with Unicode](docs/codes.png)
![Split view in the dark theme](docs/dark.png)

</details>

## Shortcuts

| Shortcut | Action |
| --- | --- |
| Ctrl+1 / Ctrl+2 / Ctrl+3 | Phonetic / Wijesekara / English |
| Ctrl+R | Convert to the other encoding and copy |
| Ctrl+B | Toggle split view |
| Ctrl+Enter | Copy the whole active text |
| Ctrl+V / Ctrl+Shift+V | Paste unchanged / paste as phonetic keys |
| Ctrl+O / Ctrl+S | Open a file / save the current text |
| Ctrl+L / Ctrl+Z | Clear / undo |
| Ctrl+Plus / Ctrl+Minus / Ctrl+0 | Enlarge / reduce / reset text size |
| F1 / Esc | Open / close the key guide |

## Compatibility and privacy

- The keyboard is active inside this app. No installation, system keyboard changes, sign-in or internet connection are needed. Text stays on the device. There is no telemetry, clipboard monitoring or automatic draft file. Save or copy your work before closing.
- No fonts are bundled. The legacy mapping targets FM Abhaya. Other fonts may use different positions. Keep the original document and check uncommon letters and punctuation before printing.
- The app marks English words in mixed FM output. Apply an English font to those words and remove their brackets after pasting. When decoding old FM input, use `[[...]]` around English passages. A plain Latin sequence can be ambiguous.
- The app handles plain text. It reads UTF-8 and byte-order-marked Unicode, with a Windows-1252 fallback for FM input. Unmapped Sinhala remains in Unicode and triggers a warning.

## Build and test

On Windows, run `build.cmd` in the project root. It uses the .NET Framework C# compiler and WPF to create `build\hype.sinhala.exe`. No package downloads or Visual Studio installation are needed.

To run all checks, render previews and package the portable release, use PowerShell 7.

```powershell
pwsh -NoProfile -File .\build.ps1 -Screenshots
```

The suite checks known keystrokes through the engine and Windows editor, generated syllables, FM codes, reverse conversion, file encodings, selections, undo and a simulated clipboard. Previews go to `build\previews`. The Windows ZIP and matching SHA-256 checksum go to `dist`.

See [release instructions](docs/RELEASING.md), [changes](CHANGELOG.md) and [keyboard and conversion details](docs/CONVERSION.md).

## Feedback

For a typing issue include the keyboard mode, exact keys with capitals, expected output and actual output. For FM issues also include the font name and conversion direction. Use a short, non-private example.

This independent project implements offline typing and conversion. It has no affiliation with Helakuru or the creators of FM fonts. The source kit includes no third-party font files or web application code.
