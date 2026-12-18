# SfocaFoto

[![CI](https://github.com/kiwiat/SfocaFoto-showcase/actions/workflows/ci.yml/badge.svg)](https://github.com/kiwiat/SfocaFoto-showcase/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Avalonia](https://img.shields.io/badge/Avalonia-12-8B44AC)
![SkiaSharp](https://img.shields.io/badge/SkiaSharp-3-2dd4bf)

**🇬🇧 [English summary below](#english)**

App desktop per **sfocare le foto col mouse**: targhe, volti, indirizzi, tutto quello che non vuoi pubblicare.
La foto non lascia mai il computer e viene salvata a piena risoluzione.

<p align="center">
  <img src="docs/img/sfocafoto.png" alt="SfocaFoto con un'auto di esempio e la targa sfocata col pennello" width="90%">
</p>

## Cosa fa

- **Pennello**: attivi la sfocatura e passi sulla foto tenendo premuto il tasto sinistro; il cerchio intorno al
  mouse si allarga e si stringe con la rotellina o con `[` `]`.
- **Due effetti**: sfocatura o pixel (mosaico), con intensità regolabile.
- **Gomma** per togliere la sfocatura dove non serve, **Annulla** e **Togli tutto**.
- **Sfoca tutta la foto** oppure **Inverti**: sfoca tutto tranne dove hai passato il pennello, utile per mettere in
  risalto un soggetto.
- **Confronto**: tieni premuto per vedere l'originale.
- **Salvataggio** in JPG, PNG o WEBP a piena risoluzione; le foto del telefono vengono raddrizzate secondo l'EXIF.
- Apri con il pulsante, con `Ctrl+O` o trascinando l'immagine nella finestra.

## Le scelte tecniche

- **Anteprima leggera, salvataggio pieno.** Mentre lavori l'effetto viene calcolato su un'anteprima di al massimo
  1600 pixel di lato, così il pennello resta fluido anche con foto molto grandi. Al salvataggio la stessa maschera
  viene applicata all'originale, con la sfocatura scalata in proporzione.
- **Una maschera, non pixel modificati.** Il pennello disegna su una maschera separata e l'immagine finale nasce
  dalla composizione di originale ed effetto: gomma, inversione e cambio di effetto non perdono qualità.
- **Core senza interfaccia.** Caricamento, effetti, maschera e salvataggio stanno in `SfocaFoto.Core` (SkiaSharp) e
  sono testati con xUnit; la finestra Avalonia si limita a passare gli eventi del mouse.

## Struttura

```
src/SfocaFoto.Core          apertura con rotazione EXIF, effetti, maschera del pennello, salvataggio
src/SfocaFoto.App           finestra Avalonia e controllo PhotoView (anteprima e pennello)
tests/SfocaFoto.Core.Tests  test xUnit del Core
scripts/installa.sh         aggiunge l'app al menu delle applicazioni su Linux
```

## Avvio e test

Serve il [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
dotnet run --project src/SfocaFoto.App
dotnet test
scripts/installa.sh     # facoltativo: icona nel menu delle applicazioni (Linux)
```

Scorciatoie: `B` attiva o ferma il pennello, `[` e `]` cambiano la grandezza, `Ctrl+Z` annulla, `Ctrl+O` apre,
`Ctrl+S` salva.

## Come è fatto

Sviluppato con **Claude Code** come assistente: architettura, decisioni tecniche e revisione sono mie, e ogni
modifica passa dai test. Questo repository è una copia pubblica del progetto in un solo commit.

---

<a id="english"></a>

## 🇬🇧 English

A desktop app to **blur parts of a photo with the mouse** (licence plates, faces, addresses), built with **.NET 10,
Avalonia and SkiaSharp**. Blur or pixelate with a resizable brush, erase, invert, blur the whole photo, compare
with the original and save at full resolution in JPG, PNG or WEBP. Photos never leave your computer.

- Effects are computed on a preview capped at 1600 px for a smooth brush; on save, the same mask is applied to the
  full-resolution original with the blur scaled accordingly.
- The brush paints a separate mask and the result is a composition of original and effect, so erasing, inverting
  or switching effect is lossless.
- A UI-free Core library with xUnit tests; EXIF orientation is honoured.

Built with **Claude Code** as an assistant; architecture, technical decisions and review are mine.
This repository is a single-commit public copy of the project.
