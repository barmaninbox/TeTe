# TeTe · Pictogram communicator

[Español](README.md)

**A pictogram communicator that adapts to the person, not the other way round.**

TeTe is an augmentative and alternative communication (AAC) app for Android. A father started it for his son,
who does not speak, and it is shared in case it can help other families.

## What it does

- **Ready to use:** starts with a basic vocabulary of 40 ARASAAC pictograms, in the device's language and with no internet needed.
- **Pictogram boards** that speak when tapped, with the device's voice or your own recordings.
- **Sentence bar** to put pictograms together, hear them in a row and send them as an image.
- **Automatic return to the main screen**, optional, after choosing a pictogram.
- **Automatic volume** based on the noise around you.
- **Your own photos**, with background removal on the device itself.
- **ARASAAC pictogram search.**
- **Import and export** of AsTeRICS Grid boards (`.grd`).
- **Tablet and phone**, with a short version to carry around.
- **Several languages:** menus in English, Spanish, Catalan, Galician and Basque; speech and pictogram search in nine languages.
- **Protected parent mode**, with a built-in manual.
- **Optional "I am lost" button:** asks for help out loud, shows the family's phone numbers and, with a SIM, sends an SMS with the location.
- **Backups** and syncing between devices through your own Google Drive.

If your device is not set to one of the menu languages, TeTe starts in English. You can change it in Settings.

## What it looks like

<p align="center">
  <img src="docs/screenshots/en/communicator.png" width="30%" alt="Communicator on a phone, with pictograms coloured by type of word">
  <img src="docs/screenshots/en/food.png" width="30%" alt="Food folder">
  <img src="docs/screenshots/en/sentence.png" width="30%" alt="The sentence shown large while it is spoken">
</p>

On a tablet, all the pictograms are shown at once:

<p align="center">
  <img src="docs/screenshots/en/tablet.png" width="80%" alt="Communicator on a tablet, with 24 pictograms">
</p>
<p align="center">
  <img src="docs/screenshots/en/tablet-toys.png" width="80%" alt="Toys folder on a tablet, with the sentence bar">
</p>

Adults set everything up in parent mode:

<p align="center">
  <img src="docs/screenshots/en/parent-mode.png" width="30%" alt="Parent mode menu">
  <img src="docs/screenshots/en/edit.png" width="30%" alt="Editing the main screen, with the phone pages marked">
  <img src="docs/screenshots/en/i-am-lost.png" width="30%" alt=""I am lost" screen with the family phone numbers">
</p>

<sub>Names and phone numbers in the screenshots are made up. Pictograms: Sergio Palao, ARASAAC, CC BY-NC-SA.</sub>

## Privacy

No servers, no accounts, no ads, no analytics. Details in the [privacy policy](PRIVACY.md#tete-privacy-policy).

## Building

You need Visual Studio with the **.NET MAUI** workload and .NET 10. Open `CommIA.csproj`, choose a device or emulator
with Android 7 or later, and press Start. `CommIA` was the app's first name and is still used in the code.
Folders, files and classes are named in English; the code inside and its comments are in Spanish.

## Translations

The English, Catalan, Galician and Basque translations were made with the help of artificial intelligence and
**need to be reviewed by people who speak each language**. Corrections are very welcome.
To add a language, copy `Resources/Raw/strings_en.json`, translate the right-hand side of each line and add its code
to `DeLaApp` in `Device/Localization.cs`.

## Contributing

Ideas and bug reports are welcome in *Issues*. **Never upload photos, voices, names or board backups of a real person**,
least of all a child.

## Licence

TeTe is **free for non-commercial use**, under the [PolyForm Noncommercial 1.0.0](LICENSE.md) licence.
An [additional permission](ADDITIONAL-PERMISSION.md) makes clear that **speech therapists, schools, hospitals, associations
and other professionals and centres, public or private, can use it free of charge** with the people they support.
Selling the app or charging for its use is not allowed.

Pictograms by Sergio Palao for [ARASAAC](https://arasaac.org), property of the Government of Aragón, licensed under CC BY-NC-SA.
Other third-party components: [CREDITS.md](CREDITS.md).

TeTe is not a medical device and does not replace the work of a professional.
