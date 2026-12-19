# Keyboard and conversion details

## Live phonetic typing

`src/Singlish.cs` processes one key at a time. A consonant normally ends in an al-lakuna. The next vowel can remove the al-lakuna or replace it with a dependent sign. A second vowel can lengthen a sign. Some clusters require the preceding physical key, such as `ch` and `kh`, which start with the same Sinhala consonant.

The editor starts in Phonetic mode. It handles English letter keys in the Unicode text box, and leaves system shortcuts, ordinary paste and other input methods alone. The keyboard does not use a dictionary. The lowercase letter `x` adds U+0D82. The uppercase letter `X` produces U+0D9E. In `sixhala`, the intermediate text is ස්, සි, සිං, සිංහ්, සිංහ, සිංහල්, සිංහල. Use `kR` for කෘ. The prefix `z` starts combinations such as `zga`, `zda` and `zha`.

`src/KeyboardEditor.cs` uses the text immediately before the caret. It edits just the changed substring, restoring the unchanged edges when WPF expands a selection to a whole cluster. Each keystroke can be undone. Backspace removes one Sinhala code point, so සිං becomes සි and then ස. Selecting a different input mode preserves the document. Paste as keys interprets the pasted string as a new series of phonetic keys. Plain paste inserts the supplied text.

The implementation is independent. Reference cases in `tests/ConverterTests.cs` cover the English alphabet in both cases, signs, compounds, alternate spellings, prefixes, words and partial input. `tests/UiTests.cs` replays the same phonetic table through WPF input events. The tests cover observed examples. An unusual sequence or future change to the reference keyboard can produce a different result.

## FM Abhaya

The table in `src/Legacy.cs` was built from the glyph positions of the installed FM Abhaya font. The release contains the character mapping and original conversion code. It does not contain the font file or a copy of another service.

A single character replacement is insufficient. For example, ක is `l`, කි is `ls`, කු is `l=`, and කෝ is `flda`. The leading kombuva must move to the left of the displayed cluster. Some characters use an entirely different glyph. For example, දු is `ÿ`.

At startup the mapper expands the base, vowel and cluster rules into two prefix trees. Each conversion consumes the longest matching sequence in a single pass. The output of a match is never fed back into the input. Reverse conversion also accepts a number of common alternative sequences.

A zero-width joiner is significant. The sequence ් + U+200D + ර is handled as rakaransaya. The corresponding sequence ending in ය is yansaya. A reduced initial ර has its own rule. Ordinary consonants following a visible al-lakuna remain separate. The converter composes split Sinhala vowel signs while leaving unrelated scripts unchanged.

FM only stores glyph codes. Different source strings can share a visual form. The converter cannot infer whether a plain Latin word in FM input was meant to be English. Use `[[...]]` around literal spans when decoding. When the editor converts mixed Unicode text, it marks English words using the FM parenthesis codes `^` and `&`. It remembers the marked words for that document. For example, `සිංහල ABC` gives `isxy, ^ABC&`. An imported FM file lacks this context. Use `[[ABC]]` for literal English in that file before decoding.

**Convert** selects the other representation and copies its contents. Selecting a tab only changes the view. This avoids a lossy round trip when the original can be preserved. Generating FM from ශ්‍රී uses `›`. The decoder also accepts the earlier `Y%S` form.

## Checking a change

1. Add an externally meaningful input and expected output to `tests/ConverterTests.cs`. Round trips alone cannot detect a pair of matching mistakes.
2. Test both directions. Include punctuation and surrounding text so a nearby match cannot consume the next letter.
3. Run `build.ps1 -Screenshots` in PowerShell 7. Inspect the visual proof at `build/previews/proof.png` on a Windows machine with FM Abhaya installed.
4. If a legacy combination is ambiguous, document the preferred representation and add decoder aliases only when the glyph sequence is known.

## Background

- [Unicode Standard, chapter 13, Sinhala](https://www.unicode.org/versions/Unicode16.0.0/core-spec/chapter-13/) describes vowel signs and reduced consonant forms.
- [Unicode Sinhala block](https://www.unicode.org/charts/nameslist/c_0D80.html) lists the characters.
- [Phonetic key reference](https://facts.helakuru.lk/sinhala-typing/phonetic) and the [public keyboard](https://www.helakuru.lk/keyboard) informed the input and output checks.
- [Helakuru keyboard guide](https://facts.helakuru.lk/keyboard/online) describes the familiar copy-and-apply-a-legacy-font workflow that inspired this independent utility.

