# Typing feel + Khmer typing practice: what changed

These files are for review. Nothing has been copied into the Unity project yet.
Every new line in an existing script is marked `// Added` and every changed line is marked `// Changed`.
To see the exact lines, open **changes.diff**: `-` lines are the project's current code and `+` lines are the new code.
Menus, HUD, pause and game over all stay in English.

> UIBuilder.cs and StartMenu.cs here already include the player name fix that is still waiting for review
> (name box typing fix + "PLEASE ENTER YOUR NAME TO PLAY"). Copying these files in brings that fix too.

## 1. Instant typing feel

Every correct letter now gives feedback right away:
- **Flash:** the enemy you hit flashes a warm red for 0.08 s.
- **Sound:** a short strike "thump" plays, with a slightly random pitch so fast typing doesn't sound robotic.
- **Strike:** Kun plays a strike animation on every correct letter (that was already done earlier).

| File | Change |
|---|---|
| `TypingFeedback.cs` (NEW, `Assets/Scripts/`) | Plays the flash and sound. The project has no sound files, so it makes the sound in code. To use your own sound, put a file named `strike` (wav, mp3 or ogg) in `Assets/Resources/KunSounds/`. Colour, length and volume are at the top of the file. |
| `enemy.cs` (team file) | Added the `OnEnemyHit` event. It is fired in 2 places in `OnTextInput`: a correct next letter, and the first letter of a new target. |
| `GameSession.cs` | `Awake()` adds TypingFeedback automatically, so no scene setup is needed. |

## 2. Typing practice: English or Khmer

A **TYPING PRACTICE** box sits to the right of the menu box, with 2 buttons:
- **ENGLISH** (Latin letters A-Z): works the same as before.
- **KHMER** (Khmer keyboard): enemies show the Khmer spelling of the same word from your word list (column `khmer_script`).
  When KHMER is picked, a gold note says "Switch your keyboard to Khmer (Win + Space) before you play."

The choice is saved for next time (`kls_typing_mode`).

**How Khmer typing works**
- Each key press is checked against the next character of the Khmer word, in the order a Khmer keyboard types it
  (consonant, then ្ + subscript consonant, then vowel). A wrong key is a mistake and breaks the combo, the same as in English.
- In Khmer practice, English keys are ignored, so a player who forgot to switch the keyboard doesn't lose their combo.
- **Why pictures:** Unity's TextMeshPro can't place Khmer vowels and stacked consonants correctly
  ([Unity bug report](https://issuetracker.unity3d.com/issues/khmer-is-displayed-wrong-when-used-in-the-text-field)).
  So each Khmer word is drawn correctly with Kantumruy Pro into a picture.
- **Progress bar:** a picture can't colour the typed letters one by one, so a gold bar under the word fills up as you type.
  This works on the enemy plates and in the typing box at Kun's feet.

| File | Change |
|---|---|
| `StartMenu.cs` | Added `TypingMode` (English/Khmer), `StartMenu.Typing`, the 2 button fields, the keyboard note field and `SetTypingMode()`. |
| `UIBuilder.cs` | Builds the TYPING PRACTICE box (new helper `TypingButton`) and wires it to StartMenu. No existing layout was moved. |
| `enemy.cs` (team file) | `ParseWordList` also keeps column 4 (Khmer). `AssignWord` picks the Khmer spelling of the same word in Khmer practice. `OnTextInput` uses a new `IsTypingKey()` instead of `char.IsLetter`, so Khmer keys get through in Khmer practice. |
| `GameUI.cs` | `ShowWord` and `SetTyping` show a Khmer word as picture + progress bar (new helpers `NewKhmerWord`, `ShowKhmerWord`). English words are drawn exactly as before. |
| `KhmerWords.cs` (NEW) | Finds the picture for a Khmer word. File name = "w" + hex code of each character. |
| `Editor/KhmerImageImporter.cs` (NEW, goes in `Assets/Scripts/Editor/`) | Imports the Khmer pictures without compression so thin letters stay sharp. |
| `khmer/words/*.png` (72 pictures, go in `Assets/Resources/KunKhmer/words/`) | One picture per Khmer word in the word list. |
| `khmer/make_khmer_images.py` + `fonts/` (go in `Tools/KhmerText/` next to `Assets`, not inside it) | Remakes the pictures after the word list changes. Needs Python + Pillow. Usage is at the top of the file. |

## 3. Word list: Bokator -> Lbokator

`wordlist/Bokator_Khmer_Word_Bank_Bilingual-v2.csv` replaces `Assets/WordList/Bokator_Khmer_Word_Bank_Bilingual-v2.csv`.
One row changed (row 56): the English word `Bokator` is now `Lbokator`, and its letter count went from 7 to 8. The Khmer ល្បុក្កតោ is unchanged.
The facts also say "Lbokator" everywhere.

## 4. Lbokator and Angkor facts

`LoreFacts.cs` (NEW) has 10 short facts in English. A random one shows at the bottom of the start menu and the game over screen as
"Did you know? ...". There is no loading screen (the menu goes straight into the fight), so they appear on those two screens.

## Testing

- **Real compile:** all game scripts plus the new ones compile against **your own Unity 6000.3.8 libraries** and the project's
  TextMeshPro, UI and Input System DLLs with **0 errors**. The editor script compiles too.
- **Gameplay tests** (`tests/gameplay`): 32/32 pass. New this time: hits on the right enemy, Khmer keys accepted one by one,
  typing all of ខ្លា defeats the enemy, a wrong Khmer key breaks the combo, English keys are ignored in Khmer practice,
  and an enemy gets the Khmer spelling from the word list in Khmer practice and KLA in English practice.
- **Start menu tests** (`tests/start-menu`): 10/10 pass, including English practice by default, the KHMER button, the keyboard note,
  and the choice being remembered.
- **Word pictures:** all 72 words were drawn with proper Khmer shaping. See **khmer/khmer_words_check_sheet.pdf**.

**Not tested (needs Unity and a Khmer keyboard):**
1. Pick KHMER, switch Windows to Khmer, and play. Enemy words look right, and the gold bar fills as you type.
2. Type a few words with subscripts (for example ខ្លា). If a correct word is refused, tell us which word and which key.
3. In both practices, each correct letter flashes the enemy and plays a thump.
4. A fact shows on the menu and the game over screen.
