#!/usr/bin/env bash
# Compila Sfoca Foto e la aggiunge al menu applicazioni (solo per l'utente corrente).
set -euo pipefail
cd "$(dirname "$0")/.."
DEST="$HOME/.local/share/sfoca-foto/app"
dotnet publish src/SfocaFoto.App -c Release -r linux-x64 --self-contained false -o "$DEST"
install -Dm644 src/SfocaFoto.App/Assets/sfoca-foto.svg "$HOME/.local/share/icons/hicolor/scalable/apps/sfoca-foto.svg"
cat > "$HOME/.local/share/applications/sfoca-foto.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Sfoca Foto
GenericName=Sfocare fotografie
Comment=Sfoca una foto col pennello, tutta o solo alcune zone, e salvala
Exec=$DEST/SfocaFoto %f
Icon=sfoca-foto
Terminal=false
Categories=Graphics;Photography;
MimeType=image/jpeg;image/png;image/webp;image/bmp;image/gif;
Keywords=blur;sfocatura;pixel;privacy;foto;
StartupWMClass=SfocaFoto
DESKTOP
command -v kbuildsycoca6 >/dev/null && kbuildsycoca6 >/dev/null 2>&1 || true
echo "Installata: cerca «Sfoca Foto» nel menu applicazioni."
