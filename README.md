# Kun Lbokator: Spirit of Angkor

A 2D typing action game made with Unity. Type the word above each enemy to strike with Kun Lbokator, the Khmer martial art, and defend the temple.

**Type fast. Fight hard. Protect the temple.**

## Demo & Download

- **Gameplay Demo:** [Watch on YouTube](https://www.youtube.com/watch?v=r_Huz26eKE4)
- **Built Game:** [Download from Google Drive](https://drive.google.com/drive/folders/1R3YLpUBI1gQrnLnuACQlCf5CL1t9vRt8?usp=sharing)

## Features

- Type in **Khmer script** or **romanized Khmer** (Latin letters), from a bank of 187 words
- Khmer or English interface
- Three difficulties: Apprentice, Warrior, Grandmaster
- Four enemy types: Neak Ta, Tiger Spirit, Dvarapala and the Yaksha boss
- Endless waves, with bosses every third wave
- Score multiplier up to x4, plus WPM and accuracy
- **Krama Fury**, an ultimate attack that defeats every enemy on screen
- Best score saved for each difficulty

## How to play

1. Enter your name, choose a difficulty and a typing mode, then press **Play**.
2. Type the word above an enemy. Each correct letter is a strike.
3. Finish the word to defeat the enemy before it drains your HP.

| Key | Action |
|---|---|
| Letter keys | Attack |
| Enter | Krama Fury, when the bar is full |
| Esc | Pause or resume (main menu on the game over screen) |

For Khmer mode, switch your computer's keyboard layout to Khmer.

A wrong letter or taking a hit resets your combo.

## Getting started

Requires **Unity 6000.3.8f1**.

```bash
git clone https://github.com/Oral012/Final_Game_Dev_Project.git
```

1. In Unity Hub, choose **Add project from disk** and select the cloned folder.
2. Open `Assets/Scenes/SampleScene.unity`.
3. Press **Play**.

## Project structure

```
Assets/
  Scripts/      Game logic (enemies, player, spawner, UI)
  Prefabs/      Kun and the enemies
  Resources/    Fonts, sounds and Khmer text images
  WordList/     Bilingual word bank (CSV)
Tools/
  KhmerText/    Python scripts that draw the Khmer text images
```

## Khmer text

TextMeshPro does not place Khmer vowels and stacked consonants correctly, so the game shows Khmer words as pre-drawn images. After editing the word list, regenerate them (needs Pillow with Raqm support):

```bash
cd Tools/KhmerText
pip install pillow
python make_khmer_images.py "../../Assets/WordList/Bokator_Khmer_Word_Bank_Bilingual-v2.csv" "../../Assets/Resources/KunKhmer"
```

## Team

| Member | Main area |
|---|---|
| Poch Seavmeng | Enemies and waves |
| Din Norakvannada | Player and animation |
| Seng Namkea | Menu and name tag |
| Phal Sambathoudom | UI design |

Course: Fundamental of Game Development, Cambodia Academy of Digital Technology (CADT)
Lecturer: Dr. Va Hongly

## Credits

Sound sources and licences are listed in [`Assets/Resources/KunSounds/SOURCES.txt`](Assets/Resources/KunSounds/SOURCES.txt).
